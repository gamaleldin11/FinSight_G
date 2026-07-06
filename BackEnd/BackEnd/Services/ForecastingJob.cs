using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BackEnd.Models;
using BackEnd.Models.ErrorModels;
using BackEnd.Repositories;
using BackEnd.Context;
using BackEnd.Hubs;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace BackEnd.Services
{
    public class ForecastingJob
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IForecastingService _forecastingService;
        private readonly ILangFlowOrchestratorClient _langFlowClient;
        private readonly FinSightContext _context;
        private readonly ILogger<ForecastingJob> _logger;
        private readonly IHubContext<FinSightHub, IFinSightClient> _hubContext;

        public ForecastingJob(IUnitOfWork unitOfWork, IForecastingService forecastingService, ILangFlowOrchestratorClient langFlowClient, FinSightContext context, ILogger<ForecastingJob> logger, IHubContext<FinSightHub, IFinSightClient> hubContext)
        {
            _unitOfWork = unitOfWork;
            _forecastingService = forecastingService;
            _langFlowClient = langFlowClient;
            _context = context;
            _logger = logger;
            _hubContext = hubContext;
        }

        public async Task ExecuteAsync(int? companyId = null)
        {
            var exceptions = new List<Exception>();
            var companies = await _unitOfWork.Companies.FindAsync(c => !c.IsDeleted && (!companyId.HasValue || c.CompanyId == companyId.Value));

            foreach (var company in companies)
            {
                try
                {
                    var simulatedToday = company.SimulatedToday ?? DateTime.Today;

                // 1. Fetch Distilled Time-Series History (scoped to THIS company).
                // Runs as a background job (no HTTP tenant), so scope explicitly and bypass the
                // global query filter — this is the "God mode" batch path over all companies.
                var aggregatedData = await _context.DailyAggregatedTransactions
                    .IgnoreQueryFilters()
                    .Where(t => t.CompanyId == company.CompanyId && t.Date <= simulatedToday)
                    .OrderBy(t => t.Date)
                    .ToListAsync();

                if (aggregatedData.Count == 0) continue;

                var dates = new List<DateTime>();
                var values = new List<decimal>();

                // 2. Accumulate Cash Balance Forward
                var currentBalance = 50000m; // Base starting balance
                foreach(var day in aggregatedData)
                {
                    currentBalance += day.NetCashFlow;
                    dates.Add(day.Date);
                    values.Add(currentBalance);
                }

                // Sync the company's real cash balance to match the dataset!
                company.CashBalance = currentBalance;
                await _context.SaveChangesAsync();

                // 3. Generate forecast
                var request = new ForecastRequest
                {
                    Values = values,
                    Timestamps = dates,
                    Horizon = 90,
                    Frequency = "D"
                };

                List<ForecastPoint> forecastPoints;
                try
                {
                    forecastPoints = await _forecastingService.GenerateForecastAsync(request);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to generate forecast via forecasting service for Company {CompanyId}", company.CompanyId);
                    Utilities.ErrorLogging(_context, ex, $"Failed to generate forecast via Nixtla for Company {company.CompanyId}", "SystemJob");
                    exceptions.Add(ex);
                    continue;
                }

                if (forecastPoints == null || forecastPoints.Count == 0) continue;

                var cash30 = GetForecastValueAtDay(forecastPoints, simulatedToday.AddDays(30));
                var cash60 = GetForecastValueAtDay(forecastPoints, simulatedToday.AddDays(60));
                var cash90 = GetForecastValueAtDay(forecastPoints, simulatedToday.AddDays(90));

                // 4. Calculate 30-day KPIs from the aggregated dataset
                var last30 = aggregatedData.TakeLast(30).ToList();
                var revenue30 = last30.Sum(d => d.TotalRevenue);
                var expense30 = last30.Sum(d => d.TotalExpense);

                // 5. Determine risk level
                var riskLevel = RiskLevel.Low;
                var lowest30 = forecastPoints.Take(30).Min(p => p.Value);
                var lowest90 = forecastPoints.Min(p => p.Value);

                if (lowest30 < company.CashThreshold) riskLevel = RiskLevel.High;
                else if (lowest90 < company.CashThreshold) riskLevel = RiskLevel.Medium;

                var dataPoints = new List<ForecastDataPoint>();

                for (int i = 0; i < dates.Count; i++)
                {
                    dataPoints.Add(new ForecastDataPoint { Date = dates[i], Value = values[i], IsPredicted = false });
                }

                foreach (var pt in forecastPoints)
                {
                    dataPoints.Add(new ForecastDataPoint { Date = pt.Date, Value = pt.Value, IsPredicted = true });
                }

                var forecast = new Forecast
                {
                    CompanyId = company.CompanyId,
                    ForecastDate = simulatedToday,
                    Cash30Days = cash30,
                    Cash60Days = cash60,
                    Cash90Days = cash90,
                    Revenue30Days = revenue30,
                    Expense30Days = expense30,
                    RiskLevel = riskLevel,
                    AIExplanation = "Pending LangFlow Orchestration...",
                    CreatedBy = "SystemJob",
                    CreatedAt = DateTime.UtcNow,
                    IsDeleted = false,
                    DataPoints = dataPoints
                };

                await _unitOfWork.Forecasts.AddAsync(forecast);
                await _unitOfWork.SaveChangesAsync();

                // Chart data (historical + predicted points) is now persisted. Notify any open
                // dashboard so it re-fetches immediately — don't wait on the LangFlow round-trip
                // below (which only adds the AI explanation + alerts and can be slow/fail).
                await _hubContext.Clients.All.ReceiveForecastUpdate(forecast.ForecastId, company.CompanyId);

                if (riskLevel == RiskLevel.High || riskLevel == RiskLevel.Medium)
                {
                    await _unitOfWork.Alerts.AddDangerAlertAsync(company.CompanyId, riskLevel, company.CashThreshold, "SystemJob");
                    await _unitOfWork.SaveChangesAsync();
                }

                // Trigger LangFlow asynchronously without blocking the HTTP request
                _ = Task.Run(() => _langFlowClient.TriggerCfoAnalysisAsync(forecast.ForecastId, company, cash30, cash60, cash90, riskLevel));
                }
                catch (Exception ex)
                {
                    // A failed SaveChanges leaves the offending entity tracked as pending on the
                    // shared context; without discarding it here, every subsequent company's
                    // SaveChanges (and even the error-log write below) re-attempts and re-fails
                    // with the same generic message. Revert first so the loop stays isolated.
                    RevertPendingChanges();
                    _logger.LogError(ex, "Failed to process ForecastingJob for Company {CompanyId}", company.CompanyId);
                    Utilities.ErrorLogging(_context, ex, $"Failed to process ForecastingJob for Company {company.CompanyId}", "SystemJob");
                    exceptions.Add(ex);
                }
            }

            if (exceptions.Any())
            {
                throw new AggregateException("One or more errors occurred during the ForecastingJob execution.", exceptions);
            }
        }

        // Discards any pending inserts/updates/deletes left on the shared context after a failed
        // save, keeping already-loaded entities tracked as Unchanged so later loop iterations can
        // still persist their own changes.
        private void RevertPendingChanges()
        {
            foreach (var entry in _context.ChangeTracker.Entries().ToList())
            {
                switch (entry.State)
                {
                    case EntityState.Added:
                        entry.State = EntityState.Detached;
                        break;
                    case EntityState.Modified:
                    case EntityState.Deleted:
                        entry.State = EntityState.Unchanged;
                        break;
                }
            }
        }

        private decimal GetForecastValueAtDay(List<ForecastPoint> points, DateTime targetDate)
        {
            var closest = points
                .OrderBy(p => Math.Abs((p.Date - targetDate).TotalDays))
                .FirstOrDefault();

            return closest?.Value ?? 0;
        }
    }
}
