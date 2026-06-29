using System;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using BackEnd.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace BackEnd.Services
{
    public class LangFlowOrchestratorClient : ILangFlowOrchestratorClient
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;
        private readonly ILogger<LangFlowOrchestratorClient> _logger;

        public LangFlowOrchestratorClient(HttpClient httpClient, IConfiguration configuration, ILogger<LangFlowOrchestratorClient> logger)
        {
            _httpClient = httpClient;
            _configuration = configuration;
            _logger = logger;
        }

        // ── Existing: CFO analysis flow ───────────────────────────────────────────

        public async Task TriggerCfoAnalysisAsync(int forecastId, Company company, decimal cash30, decimal cash60, decimal cash90, RiskLevel riskLevel)
        {
            try
            {
                var langFlowUrl = _configuration["LangFlow:WebhookUrl"];
                var langFlowApiKey = _configuration["LangFlow:ApiKey"];

                if (string.IsNullOrEmpty(langFlowUrl))
                {
                    _logger.LogWarning("LangFlow:WebhookUrl is not configured. Skipping async trigger.");
                    return;
                }

                var payload = new
                {
                    input_value = $"Analyze the financial health for Company {company.CompanyId} using Forecast ID {forecastId}.",
                    input_type = "chat",
                    output_type = "chat"
                };

                await PostToLangFlowAsync(langFlowUrl, langFlowApiKey, payload);
                _logger.LogInformation($"Successfully triggered LangFlow CFO analysis for Forecast {forecastId}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to trigger LangFlow CFO analysis");
            }
        }

        // ── New: RAG chat flow ────────────────────────────────────────────────────

        public async Task<string> AskRagChatAsync(string question, string sessionId)
        {
            var langFlowUrl = _configuration["LangFlow:RagChatUrl"];
            var langFlowApiKey = _configuration["LangFlow:ApiKey"];

            if (string.IsNullOrEmpty(langFlowUrl))
            {
                _logger.LogWarning("LangFlow:RagChatUrl is not configured.");
                return "AI assistant is not configured.";
            }

            var payload = new
            {
                input_value = question,
                input_type = "chat",
                output_type = "chat",
                session_id = sessionId
            };

            try
            {
                var responseBody = await PostToLangFlowAsync(langFlowUrl, langFlowApiKey, payload);
                return ParseChatResponse(responseBody);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to call LangFlow RAG chat");
                return "I could not process your request at this time. Please try again.";
            }
        }

        // ── Shared helpers ────────────────────────────────────────────────────────

        private async Task<string> PostToLangFlowAsync(string url, string? apiKey, object payload)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, url);
            request.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

            if (!string.IsNullOrEmpty(apiKey))
                request.Headers.Add("x-api-key", apiKey);

            var response = await _httpClient.SendAsync(request);
            var body = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError($"LangFlow returned {response.StatusCode}: {body}");
                throw new Exception($"LangFlow error {response.StatusCode}");
            }

            return body;
        }

        private static string ParseChatResponse(string responseBody)
        {
            try
            {
                using var doc = JsonDocument.Parse(responseBody);
                // LangFlow v1 run response: outputs[0].outputs[0].results.message.text
                var outputs = doc.RootElement
                    .GetProperty("outputs")[0]
                    .GetProperty("outputs")[0]
                    .GetProperty("results")
                    .GetProperty("message")
                    .GetProperty("text")
                    .GetString();

                return outputs ?? "No response from AI.";
            }
            catch
            {
                // Fallback: return raw body if parsing fails
                return responseBody;
            }
        }
    }
}