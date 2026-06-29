using BackEnd.Models.Scenarios;

namespace BackEnd.Services.Scenarios
{
    /// <summary>
    /// Generates in-memory cash-flow deltas implied by a single ScenarioEvent.
    /// Results are NEVER written to any database table — kept in memory only.
    /// </summary>
    public class ScenarioTransactionGenerator : IScenarioTransactionGenerator
    {
        public List<(DateOnly Date, decimal Amount)> GenerateDeltas(ScenarioEvent scenarioEvent, DateOnly horizonEnd)
        {
            var deltas = new List<(DateOnly, decimal)>();

            // One-time amount: single delta on StartDate
            if (scenarioEvent.OneTimeAmount.HasValue)
            {
                if (scenarioEvent.StartDate <= horizonEnd)
                {
                    deltas.Add((scenarioEvent.StartDate, scenarioEvent.OneTimeAmount.Value));
                }
            }

            // Recurring amount: one delta per month from StartDate to EndDate (or horizonEnd)
            if (scenarioEvent.RecurringAmount.HasValue)
            {
                var endDate = scenarioEvent.EndDate.HasValue && scenarioEvent.EndDate.Value < horizonEnd
                    ? scenarioEvent.EndDate.Value
                    : horizonEnd;

                var current = scenarioEvent.StartDate;
                var amount = scenarioEvent.RecurringAmount.Value;
                var monthIndex = 0;

                while (current <= endDate)
                {
                    decimal monthAmount;

                    if (scenarioEvent.RecurringGrowthPct.HasValue && monthIndex > 0)
                    {
                        // Compound monthly: amount * (1 + pct/100)^month
                        var growthFactor = (double)(1 + scenarioEvent.RecurringGrowthPct.Value / 100m);
                        monthAmount = amount * (decimal)Math.Pow(growthFactor, monthIndex);
                    }
                    else
                    {
                        monthAmount = amount;
                    }

                    deltas.Add((current, monthAmount));

                    // Advance by one month, clamping to end-of-month correctly
                    var nextYear = current.Year;
                    var nextMonth = current.Month + 1;
                    if (nextMonth > 12) { nextMonth = 1; nextYear++; }
                    var nextDay = Math.Min(current.Day, DateTime.DaysInMonth(nextYear, nextMonth));
                    current = new DateOnly(nextYear, nextMonth, nextDay);
                    monthIndex++;
                }
            }

            return deltas;
        }
    }
}
