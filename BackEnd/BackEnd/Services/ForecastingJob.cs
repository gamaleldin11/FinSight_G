using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BackEnd.Models;
using BackEnd.Models.ErrorModels;
using BackEnd.Repositories;
using BackEnd.Context;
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

        public ForecastingJob(IUnitOfWork unitOfWork, IForecastingService forecastingService, ILangFlowOrchestratorClient langFlowClient, FinSightContext context, ILogger<ForecastingJob> logger)
        {
            _unitOfWork = unitOfWork;
            _forecastingService = forecastingService;
            _langFlowClient = langFlowClient;
            _context = context;
            _logger = logger;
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

                // 1. Fetch Distilled Time-Series History
                var aggregatedData = await _context.Transactions
                    .Where(t => t.CompanyId == company.CompanyId && !t.IsDeleted && t.Date <= simulatedToday)
                    .GroupBy(t => t.Date.Date)
                    .Select(g => new DailyAggregatedTransaction
                    {
                        Date = g.Key,
                        NetCashFlow = g.Sum(t => t.Type == TransactionType.Revenue ? t.Amount : -t.Amount),
                        TotalRevenue = g.Sum(t => t.Type == TransactionType.Revenue ? t.Amount : 0),
                        TotalExpense = g.Sum(t => t.Type == TransactionType.Expense ? -t.Amount : 0)
                    })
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

                if (riskLevel == RiskLevel.High || riskLevel == RiskLevel.Medium)
                {
                    await _unitOfWork.Alerts.AddDangerAlertAsync(company.CompanyId, riskLevel, company.CashThreshold, "SystemJob");
                    await _unitOfWork.SaveChangesAsync();
                }

                // Trigger LangFlow asynchronously
                await _langFlowClient.TriggerCfoAnalysisAsync(forecast.ForecastId, company, cash30, cash60, cash90, riskLevel);
                }
                catch (Exception ex)
                {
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

        private decimal GetForecastValueAtDay(List<ForecastPoint> points, DateTime targetDate)
        {
            var closest = points
                .OrderBy(p => Math.Abs((p.Date - targetDate).TotalDays))
                .FirstOrDefault();

            return closest?.Value ?? 0;
        }
    }
}
