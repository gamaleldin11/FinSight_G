using System.Text;
using System.Text.Json;

namespace BackEnd.Services.Scenarios
{
    /// <summary>
    /// Mirrors the production LangFlowOrchestratorClient exactly.
    /// Reads LangFlow:ScenarioWebhookUrl (NOT the existing WebhookUrl).
    /// Fire-and-forget: never throws to the caller, logs errors internally.
    /// </summary>
    public class ScenarioLangFlowOrchestratorClient : IScenarioLangFlowOrchestratorClient
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;
        private readonly ILogger<ScenarioLangFlowOrchestratorClient> _logger;

        public ScenarioLangFlowOrchestratorClient(
            HttpClient httpClient,
            IConfiguration configuration,
            ILogger<ScenarioLangFlowOrchestratorClient> logger)
        {
            _httpClient = httpClient;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task TriggerScenarioAnalysisAsync(int scenarioId, int scenarioForecastId)
        {
            try
            {
                // Use ScenarioWebhookUrl — never the production WebhookUrl
                var webhookUrl = _configuration["LangFlow:ScenarioWebhookUrl"];
                var apiKey = _configuration["LangFlow:ApiKey"];

                if (string.IsNullOrEmpty(webhookUrl) || webhookUrl.StartsWith("<PLACEHOLDER"))
                {
                    _logger.LogWarning(
                        "LangFlow:ScenarioWebhookUrl is not configured. Skipping scenario analysis trigger for ScenarioId {ScenarioId}.",
                        scenarioId);
                    return;
                }

                var payload = new
                {
                    input_value = $"Analyze ITI scenario financial health for ScenarioId {scenarioId}.",
                    input_type = "chat",
                    output_type = "chat"
                };

                var content = new StringContent(
                    JsonSerializer.Serialize(payload),
                    Encoding.UTF8,
                    "application/json");

                if (!string.IsNullOrEmpty(apiKey))
                {
                    _httpClient.DefaultRequestHeaders.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiKey);

                    if (!_httpClient.DefaultRequestHeaders.Contains("x-api-key"))
                        _httpClient.DefaultRequestHeaders.Add("x-api-key", apiKey);
                }

                var response = await _httpClient.PostAsync(webhookUrl, content);

                if (!response.IsSuccessStatusCode)
                {
                    var body = await response.Content.ReadAsStringAsync();
                    _logger.LogError(
                        "Scenario Langflow trigger failed. Status: {Status}. Body: {Body}",
                        response.StatusCode, body);
                }
                else
                {
                    _logger.LogInformation(
                        "Scenario Langflow triggered successfully for ScenarioId {ScenarioId}, ForecastId {ForecastId}.",
                        scenarioId, scenarioForecastId);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Failed to trigger Scenario Langflow for ScenarioId {ScenarioId}.", scenarioId);
            }
        }
    }
}
