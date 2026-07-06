using System.Text.Json;
using BackEnd.Context;
using BackEnd.Models.Scenarios;
using Microsoft.EntityFrameworkCore;

namespace BackEnd.Services.Scenarios
{
    /// <summary>
    /// Builds ScenarioForecast rows. Reads the real base forecast (read-only) and
    /// applies in-memory event deltas on top. Never mutates real forecasts or transactions.
    /// </summary>
    public class ScenarioForecastService : IScenarioForecastService
    {
        private readonly FinSightContext _context;
        private readonly IScenarioTransactionGenerator _deltaGenerator;
        private readonly ILogger<ScenarioForecastService> _logger;

        public ScenarioForecastService(
            FinSightContext context,
            IScenarioTransactionGenerator deltaGenerator,
            ILogger<ScenarioForecastService> logger)
        {
            _context = context;
            _deltaGenerator = deltaGenerator;
            _logger = logger;
        }

        public async Task<ScenarioForecast> BuildScenarioForecastAsync(int scenarioId)
        {
            // 1. Load scenario + active events only
            var scenario = await _context.Scenarios
                .Include(s => s.Events.Where(e => e.IsActive))
                .FirstOrDefaultAsync(s => s.Id == scenarioId)
                ?? throw new InvalidOperationException($"Scenario {scenarioId} not found.");

            var activeEvents = scenario.Events;
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var horizonEnd = today.AddDays(scenario.HorizonDays);

            // 2. Load the latest real base forecast for THIS scenario's company (read-only).
            // Scope explicitly by the scenario's company and bypass the ambient tenant filter so
            // this is correct whether invoked by an Owner request or the (untenanted) agent tools.
            var baseForecast = await _context.Forecasts
                .IgnoreQueryFilters()
                .Where(f => !f.IsDeleted && f.CompanyId == scenario.CompanyId)
                .OrderByDescending(f => f.ForecastDate)
                .FirstOrDefaultAsync();

            // Build a date→balance lookup from the base forecast DataPoints
            Dictionary<DateOnly, decimal> balanceLookup;

            if (baseForecast != null)
            {
                var dataPoints = await _context.ForecastDataPoints
                    .Where(dp => dp.ForecastId == baseForecast.ForecastId)
                    .OrderBy(dp => dp.Date)
                    .ToListAsync();

                balanceLookup = dataPoints.ToDictionary(
                    dp => DateOnly.FromDateTime(dp.Date),
                    dp => dp.Value);
            }
            else
            {
                balanceLookup = new Dictionary<DateOnly, decimal>();
            }

            // 3. Generate in-memory deltas for each active event
            var allDeltas = new List<(DateOnly Date, decimal Amount)>();
            foreach (var ev in activeEvents)
            {
                var deltas = _deltaGenerator.GenerateDeltas(ev, horizonEnd);
                allDeltas.AddRange(deltas);
            }

            // 4. Build daily balances array for the full horizon, applying deltas cumulatively
            // Each delta on date D affects every day >= D (forward-cumulative)
            var dailyBalances = new List<DailyBalance>();

            // Build a net-delta-per-day map
            var deltaByDay = allDeltas
                .GroupBy(d => d.Date)
                .ToDictionary(g => g.Key, g => g.Sum(x => x.Amount));

            // Walk from today through horizonEnd, maintaining a running cumulative delta
            decimal cumulativeDelta = 0;
            for (var date = today; date <= horizonEnd; date = date.AddDays(1))
            {
                if (deltaByDay.TryGetValue(date, out var dayDelta))
                    cumulativeDelta += dayDelta;

                var baseBalance = balanceLookup.TryGetValue(date, out var b) ? b : 0m;
                dailyBalances.Add(new DailyBalance
                {
                    Date = date.ToString("yyyy-MM-dd"),
                    Balance = baseBalance + cumulativeDelta
                });
            }

            // 5. Persist a new ScenarioForecast — never touching the real Forecasts table
            var scenarioForecast = new ScenarioForecast
            {
                ScenarioId = scenarioId,
                BaseForecastId = baseForecast?.ForecastId,
                DailyBalancesJson = JsonSerializer.Serialize(dailyBalances),
                CreatedAt = DateTime.UtcNow
            };

            _context.ScenarioForecasts.Add(scenarioForecast);
            await _context.SaveChangesAsync();

            _logger.LogInformation(
                "Built ScenarioForecast {Id} for Scenario {ScenarioId} on base forecast {BaseForecastId}",
                scenarioForecast.Id, scenarioId, baseForecast?.ForecastId);

            return scenarioForecast;
        }
    }

    // Internal DTO for serialization only — never a DB entity
    internal class DailyBalance
    {
        public string Date { get; set; } = string.Empty;
        public decimal Balance { get; set; }
    }
}
