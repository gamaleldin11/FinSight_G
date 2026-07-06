using System.Text;
using System.Text.Json;
using BackEnd.Context;
using BackEnd.Models.Scenarios;
using BackEnd.Controllers;
using Microsoft.Extensions.DependencyInjection;

namespace BackEnd.Services.Scenarios
{
    /// <summary>
    /// Mirrors the production LangFlowOrchestratorClient exactly.
    /// Reads LangFlow:ScenarioWebhookUrl.
    /// Fire-and-forget: never throws to the caller, logs errors internally, and saves directly to DB.
    /// </summary>
    public class ScenarioLangFlowOrchestratorClient : IScenarioLangFlowOrchestratorClient
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;
        private readonly ILogger<ScenarioLangFlowOrchestratorClient> _logger;
        private readonly IServiceScopeFactory _scopeFactory;

        public ScenarioLangFlowOrchestratorClient(
            HttpClient httpClient,
            IConfiguration configuration,
            ILogger<ScenarioLangFlowOrchestratorClient> logger,
            IServiceScopeFactory scopeFactory)
        {
            _httpClient = httpClient;
            _configuration = configuration;
            _logger = logger;
            _scopeFactory = scopeFactory;
        }

        public async Task TriggerScenarioAnalysisAsync(int scenarioId, int scenarioForecastId)
        {
            try
            {
                var webhookUrl = _configuration["LangFlow:ScenarioWebhookUrl"];
                var apiKey = _configuration["LangFlow:ApiKey"];

                if (string.IsNullOrEmpty(webhookUrl) || webhookUrl.StartsWith("<PLACEHOLDER"))
                {
                    _logger.LogWarning("LangFlow:ScenarioWebhookUrl is not configured. Skipping trigger.");
                    await SaveErrorResultAsync(scenarioId, scenarioForecastId, "LangFlow is not configured. Please set a valid webhook URL.");
                    return;
                }

                var payload = new
                {
                    input_value = $"Analyze ITI scenario financial health for ScenarioId {scenarioId}. IMPORTANT: You MUST use your tools to fetch the scenario context and forecast data first. However, when you are ready to submit the final results, do NOT call the PostScenarioResult webhook tool. Instead, output the final result directly as a raw JSON object in this chat response. The JSON must contain 'aiExplanation' (string) and 'alerts' (array of objects with 'alertType', 'severity', 'message', 'suggestedAction'). CacheBuster: {Guid.NewGuid()}",
                    input_type = "chat",
                    output_type = "chat"
                };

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
                var body = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogError("Scenario Langflow trigger failed. Status: {Status}. Body: {Body}", response.StatusCode, body);
                    await SaveErrorResultAsync(scenarioId, scenarioForecastId, "The AI Orchestrator encountered an error (e.g., token limit exceeded).");
                    return;
                }

                _logger.LogInformation("Scenario Langflow triggered successfully for ScenarioId {ScenarioId}.", scenarioId);

                var aiText = ParseChatResponse(body);

                ScenarioResultWebhookPayload? payloadParsed = null;
                try
                {
                    var cleanText = aiText.Trim();
                    if (cleanText.StartsWith("```json"))
                    {
                        cleanText = cleanText.Substring(7, cleanText.Length - 10).Trim();
                    }
                    else if (cleanText.StartsWith("```"))
                    {
                        cleanText = cleanText.Substring(3, cleanText.Length - 6).Trim();
                    }

                    payloadParsed = JsonSerializer.Deserialize<ScenarioResultWebhookPayload>(cleanText, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                }
                catch { }

                await SaveSuccessResultAsync(scenarioId, scenarioForecastId, payloadParsed, aiText);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to trigger Scenario Langflow for ScenarioId {ScenarioId}.", scenarioId);
                await SaveErrorResultAsync(scenarioId, scenarioForecastId, "Failed to connect to the AI Orchestrator.");
            }
        }

        private static string ParseChatResponse(string responseBody)
        {
            try
            {
                using var doc = JsonDocument.Parse(responseBody);
                var outputs = doc.RootElement
                    .GetProperty("outputs")[0]
                    .GetProperty("outputs")[0]
                    .GetProperty("results")
                    .GetProperty("message")
                    .GetProperty("text")
                    .GetString();

                return outputs ?? string.Empty;
            }
            catch
            {
                return responseBody;
            }
        }

        private async Task SaveSuccessResultAsync(int scenarioId, int forecastId, ScenarioResultWebhookPayload? payload, string fallbackText)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<FinSightContext>();

                var result = new ScenarioResult
                {
                    ScenarioId = scenarioId,
                    ScenarioForecastId = forecastId,
                    AIExplanation = payload != null && !string.IsNullOrWhiteSpace(payload.AIExplanation) ? payload.AIExplanation : fallbackText,
                    CreatedAt = DateTime.UtcNow,
                    Alerts = new List<ScenarioAlert>()
                };

                if (payload?.Alerts != null)
                {
                    foreach (var a in payload.Alerts)
                    {
                        result.Alerts.Add(new ScenarioAlert
                        {
                            AlertType = Enum.TryParse<ScenarioAlertType>(a.AlertType.ToString(), true, out var aType) ? aType : ScenarioAlertType.ThresholdBreach,
                            Severity = Enum.TryParse<ScenarioAlertSeverity>(a.Severity.ToString(), true, out var sev) ? sev : ScenarioAlertSeverity.Medium,
                            Message = a.Message ?? string.Empty,
                            SuggestedAction = a.SuggestedAction ?? string.Empty,
                            CreatedAt = DateTime.UtcNow
                        });
                    }
                }

                context.ScenarioResults.Add(result);
                await context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving success scenario result.");
            }
        }

        private async Task SaveErrorResultAsync(int scenarioId, int forecastId, string errorMsg)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<FinSightContext>();

                var result = new ScenarioResult
                {
                    ScenarioId = scenarioId,
                    ScenarioForecastId = forecastId,
                    AIExplanation = errorMsg,
                    CreatedAt = DateTime.UtcNow,
                    Alerts = new List<ScenarioAlert>()
                };

                context.ScenarioResults.Add(result);
                await context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving failure scenario result.");
            }
        }
    }
}
