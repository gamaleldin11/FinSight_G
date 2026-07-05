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

                // Build a per-request message and set auth headers ON IT, never on the shared
                // HttpClient.DefaultRequestHeaders. CompareInvestors fires several of these
                // concurrently (Task.Run per investor option) on the SAME client instance, so
                // mutating DefaultRequestHeaders races across threads and can throw / duplicate
                // headers. Per-request headers are thread-safe.
                using var request = new HttpRequestMessage(HttpMethod.Post, webhookUrl)
                {
                    Content = new StringContent(
                        JsonSerializer.Serialize(payload),
                        Encoding.UTF8,
                        "application/json")
                };

                if (!string.IsNullOrEmpty(apiKey))
                {
                    request.Headers.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiKey);
                    request.Headers.Add("x-api-key", apiKey);
                }

                var response = await _httpClient.SendAsync(request);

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
