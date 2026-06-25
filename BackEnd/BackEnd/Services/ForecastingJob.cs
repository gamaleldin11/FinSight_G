using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BackEnd.Models;
using BackEnd.Repositories;

namespace BackEnd.Services
{
    public class ForecastingJob
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IForecastingService _forecastingService;
        private readonly ILLMService _llmService;

        public ForecastingJob(IUnitOfWork unitOfWork, IForecastingService forecastingService, ILLMService llmService)
        {
            _unitOfWork = unitOfWork;
            _forecastingService = forecastingService;
            _llmService = llmService;
        }

        public async Task ExecuteAsync()
        {
            var companies = await _unitOfWork.Companies.FindAsync(c => !c.IsDeleted);

            var today = DateTime.Today;

            // Persist every company's forecast (and any danger alert) atomically:
            // either all inserts for this run commit together, or none do.
            await _unitOfWork.ExecuteTransactionAsync(async () =>
            {
            foreach (var company in companies)
            {
                // Fetch company's transactions
                var transactions = (await _unitOfWork.Transactions
                    .FindAsync(t => t.CompanyId == company.CompanyId && !t.IsDeleted))
                    .OrderBy(t => t.Date)
                    .ToList();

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

                // Generate CFO LLM Prompt
                var prompt = $@"
Analyze the 90-day cash flow forecast for company '{company.Name}' (Industry: {company.Industry}).

Current Metrics:
- Current Cash Balance: ${company.CashBalance:N2}
- Minimum Safety Cash Threshold: ${company.CashThreshold:N2}

Forecasted Cash Balances:
- Day 30 Forecast: ${cash30:N2}
- Day 60 Forecast: ${cash60:N2}
- Day 90 Forecast: ${cash90:N2}

System Assessment:
- Calculated Risk Level: {riskLevel}

Please provide:
1. A brief 1-2 sentence executive summary of the cash flow trajectory.
2. Specific risks based on the threshold breach or cash trajectory.
3. Actionable recommendations (e.g. accelerating receivables, deferring payables, managing operating costs).

Keep the analysis professional, clear, and actionable. Do not mention system internals.
";

                string aiExplanation;
                try
                {
                    aiExplanation = await _llmService.GenerateInsightAsync(prompt);
                }
                catch (Exception ex)
                {
                    aiExplanation = $"[AI CFO Insight currently unavailable: {ex.Message}]";
                }

                // Create forecast record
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
                    AIExplanation = aiExplanation,
                    CreatedBy = "SystemJob",
                    CreatedAt = DateTime.UtcNow,
                    IsDeleted = false
                };

                await _unitOfWork.Forecasts.AddAsync(forecast);

                // Trigger alerts for high or medium risks via the unified danger-alert path
                if (riskLevel == RiskLevel.High || riskLevel == RiskLevel.Medium)
                {
                    await _unitOfWork.Alerts.AddDangerAlertAsync(
                        company.CompanyId,
                        riskLevel,
                        company.CashThreshold,
                        "SystemJob");
                }
            }
            });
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
