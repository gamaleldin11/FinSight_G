using BackEnd.Models.Scenarios;

namespace BackEnd.Services.Scenarios
{
    public interface IScenarioTransactionGenerator
    {
        /// <summary>
        /// Generates in-memory cash-flow deltas for a single ScenarioEvent over the given horizon.
        /// The result is never persisted to any transaction table.
        /// </summary>
        List<(DateOnly Date, decimal Amount)> GenerateDeltas(ScenarioEvent scenarioEvent, DateOnly horizonEnd);
    }
}
