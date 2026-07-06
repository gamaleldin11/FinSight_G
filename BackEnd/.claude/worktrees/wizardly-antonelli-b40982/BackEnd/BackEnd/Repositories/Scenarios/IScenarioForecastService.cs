using BackEnd.Models.Scenarios;

namespace BackEnd.Services.Scenarios
{
    public interface IScenarioForecastService
    {
        /// <summary>
        /// Builds a new ScenarioForecast row by layering active event deltas
        /// on top of the latest real base forecast's daily balances.
        /// The real forecast is read-only — this never mutates it.
        /// </summary>
        Task<ScenarioForecast> BuildScenarioForecastAsync(int scenarioId);
    }
}
