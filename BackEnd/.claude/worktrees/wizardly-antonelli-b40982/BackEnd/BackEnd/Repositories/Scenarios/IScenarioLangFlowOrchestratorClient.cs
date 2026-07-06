namespace BackEnd.Services.Scenarios
{
    public interface IScenarioLangFlowOrchestratorClient
    {
        /// <summary>
        /// Fire-and-forget: POSTs to the scenario Langflow webhook and returns immediately.
        /// Never throws to the caller — exceptions are logged only.
        /// </summary>
        Task TriggerScenarioAnalysisAsync(int scenarioId, int scenarioForecastId);
    }
}
