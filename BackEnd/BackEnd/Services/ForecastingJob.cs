using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using BackEnd.Context;
using BackEnd.Models;

namespace BackEnd.Services
{
    public class ForecastingJob
    {
        private readonly FinSightContext _context;
        private readonly IForecastingService _forecastingService;
        private readonly ILangFlowOrchestratorClient _langFlowClient;

        public ForecastingJob(FinSightContext context, IForecastingService forecastingService, ILangFlowOrchestratorClient langFlowClient)
        {
            _context = context;
            _forecastingService = forecastingService;
            _langFlowClient = langFlowClient;
        }

        public async Task ExecuteAsync()
        {
            var companies = await _context.Companies
                .Where(c => !c.IsDeleted)
                .ToListAsync();

            var today = DateTime.Today;

            foreach (var company in companies)
            {
                // Fetch company's transactions
                var transactions = await _context.Transactions
                    .Where(t => t.CompanyId == company.CompanyId && !t.IsDeleted)
                    .OrderBy(t => t.Date)
                    .ToListAsync();

                var dates = new List<DateTime>();
                var values = new List<decimal>();

                // Reconstruct historical daily cash balances for the past 30 days
                var currentReconstructed = company.CashBalance;
                for (int i = 0; i < 30; i++)
                {
                    var targetDate = today.AddDays(-i);
                    dates.Insert(0, targetDate);
                    values.Insert(0, currentReconstructed);

                    // Reconstruct previous day balance by reversing transaction movements on this day
                    var dayTx = transactions.Where(t => t.Date.Date == targetDate.Date).ToList();
                    var netFlow = dayTx.Sum(t => t.Type == TransactionType.Revenue ? t.Amount : -t.Amount);
                    currentReconstructed -= netFlow;
                }

                // Generate forecast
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
                catch (Exception)
                {
                    // Fallback in case of absolute service failure
                    continue;
                }

                if (forecastPoints == null || forecastPoints.Count == 0)
                {
                    continue;
                }

                // Extract values at Day 30, Day 60, and Day 90
                var cash30 = GetForecastValueAtDay(forecastPoints, today.AddDays(30));
                var cash60 = GetForecastValueAtDay(forecastPoints, today.AddDays(60));
                var cash90 = GetForecastValueAtDay(forecastPoints, today.AddDays(90));

                // Calculate historical 30-day revenue and expenses as baselines
                var revenue30 = transactions
                    .Where(t => t.Date >= today.AddDays(-30) && t.Type == TransactionType.Revenue)
                    .Sum(t => t.Amount);

                var expense30 = transactions
                    .Where(t => t.Date >= today.AddDays(-30) && t.Type == TransactionType.Expense)
                    .Sum(t => t.Amount);

                // Determine risk level based on threshold breaches in the forecast
                var riskLevel = RiskLevel.Low;
                var lowest30 = forecastPoints.Take(30).Min(p => p.Value);
                var lowest90 = forecastPoints.Min(p => p.Value);

                if (lowest30 < company.CashThreshold)
                {
                    riskLevel = RiskLevel.High;
                }
                else if (lowest90 < company.CashThreshold)
                {
                    riskLevel = RiskLevel.Medium;
                }

                // Create forecast record (AIExplanation is pending)
                var forecast = new Forecast
                {
                    CompanyId = company.CompanyId,
                    ForecastDate = today,
                    Cash30Days = cash30,
                    Cash60Days = cash60,
                    Cash90Days = cash90,
                    Revenue30Days = revenue30,
                    Expense30Days = expense30,
                    RiskLevel = riskLevel,
                    AIExplanation = "Pending LangFlow Orchestration...",
                    CreatedBy = "SystemJob",
                    CreatedAt = DateTime.UtcNow,
                    IsDeleted = false
                };

                await _context.Forecasts.AddAsync(forecast);
                
                // Save changes now so the ForecastId is generated before triggering LangFlow
                await _context.SaveChangesAsync();

                // Trigger LangFlow asynchronously (Webhooks will handle the alerts later)
                await _langFlowClient.TriggerCfoAnalysisAsync(forecast.ForecastId, company, cash30, cash60, cash90, riskLevel);
            }

            await _context.SaveChangesAsync();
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
