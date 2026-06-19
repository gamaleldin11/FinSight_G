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
                if (string.IsNullOrEmpty(langFlowUrl))
                {
                    _logger.LogWarning("LangFlow:WebhookUrl is not configured. Skipping async trigger.");
                    return;
                }

                var payload = new
                {
                    ForecastId = forecastId,
                    CompanyId = company.CompanyId,
                    CompanyName = company.Name,
                    Industry = company.Industry,
                    CurrentCash = company.CashBalance,
                    CashThreshold = company.CashThreshold,
                    Day30Forecast = cash30,
                    Day60Forecast = cash60,
                    Day90Forecast = cash90,
                    RiskLevel = riskLevel.ToString()
                };

                var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

                var response = await _httpClient.PostAsync(langFlowUrl, content);
                
                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogError($"LangFlow Trigger failed with status: {response.StatusCode}");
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
