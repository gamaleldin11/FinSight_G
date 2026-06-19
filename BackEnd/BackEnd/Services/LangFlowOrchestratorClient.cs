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

                // Format the payload exactly as LangFlow expects it
                var payload = new
                {
                    input_value = $"Analyze the financial health for Company {company.CompanyId} using Forecast ID {forecastId}.",
                    input_type = "chat",
                    output_type = "chat"
                };

                var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

                if (!string.IsNullOrEmpty(langFlowApiKey))
                {
                    _httpClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", langFlowApiKey);
                    if (!_httpClient.DefaultRequestHeaders.Contains("x-api-key"))
                    {
                        _httpClient.DefaultRequestHeaders.Add("x-api-key", langFlowApiKey);
                    }
                }

                var response = await _httpClient.PostAsync(langFlowUrl, content);
                
                if (!response.IsSuccessStatusCode)
                {
                    var errorBody = await response.Content.ReadAsStringAsync();
                    _logger.LogError($"LangFlow Trigger failed with status: {response.StatusCode}. Response: {errorBody}");
                }
                else
                {
                    _logger.LogInformation($"Successfully triggered LangFlow orchestration for Forecast {forecastId}");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to trigger LangFlow Orchestrator");
            }
        }
    }
}
