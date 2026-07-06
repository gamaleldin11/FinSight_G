using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using BackEnd.Services;

namespace BackEnd.Infrastructure.Forecasting
{
    /// <summary>
    /// Configuration settings for the forecasting service.
    /// </summary>
    public class ForecastingSettings
    {
        public string ApiKey { get; set; } = string.Empty;
        public string BaseUrl { get; set; } = "https://api.nixtla.io";
    }

    /// <summary>
    /// Client for interacting with the Nixtla TimeGPT forecasting API.
    /// This implementation resides in the Infrastructure layer as it deals with external HTTP communication.
    /// </summary>
    public class NixtlaTimeGptClient : IForecastingService
    {
        private readonly HttpClient _httpClient;
        private readonly ForecastingSettings _settings;
        private readonly Microsoft.Extensions.Logging.ILogger<NixtlaTimeGptClient> _logger;

        public NixtlaTimeGptClient(HttpClient httpClient, IOptionsSnapshot<ForecastingSettings> settings, Microsoft.Extensions.Logging.ILogger<NixtlaTimeGptClient> logger)
        {
            _httpClient = httpClient;
            _settings = settings.Value;
            _logger = logger;
        }

        /// <summary>
        /// Generates a forecast using the Nixtla TimeGPT API based on the provided request parameters.
        /// </summary>
        /// <param name="request">The forecasting request containing historical data and horizon.</param>
        /// <returns>A list of forecasted points.</returns>
        public async Task<List<ForecastPoint>> GenerateForecastAsync(ForecastRequest request)
        {
            if (request == null || request.Values == null || request.Values.Count == 0)
            {
                throw new ArgumentException("Request must contain historical time-series values.");
            }

            var apiKey = _settings.ApiKey;
            var baseUrl = string.IsNullOrEmpty(_settings.BaseUrl) ? "https://api.nixtla.io" : _settings.BaseUrl;

            if (string.IsNullOrWhiteSpace(apiKey))
                throw new InvalidOperationException("Nixtla API key (ForecastingSettings:ApiKey) is not configured.");

            try
            {
                using var requestMessage = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}/v2/forecast");
                requestMessage.Headers.Add("Authorization", $"Bearer {apiKey}");

                // Format structure expected by Nixtla TimeGPT v2:
                var requestBody = new
                {
                    series = new
                    {
                        y = request.Values.Select(v => (double)v).ToList(),
                        sizes = new List<int> { request.Values.Count },
                        X = (object)null,
                        X_future = (object)null
                    },
                    model = "timegpt-1",
                    h = request.Horizon,
                    freq = request.Frequency,
                    clean_ex_first = true,
                    level = (object)null,
                    finetune_steps = 0,
                    finetune_depth = 1,
                    finetune_loss = "default",
                    finetuned_model_id = (object)null,
                    feature_contributions = false,
                    multivariate = false
                };

                var jsonContent = JsonSerializer.Serialize(requestBody);
                requestMessage.Content = new StringContent(jsonContent, Encoding.UTF8, "application/json");

                var response = await _httpClient.SendAsync(requestMessage);
                response.EnsureSuccessStatusCode();

                var responseBody = await response.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(responseBody);
                var root = doc.RootElement;

                var points = new List<ForecastPoint>();
                
                // Nixtla API V2 returns data in the format:
                // {"input_tokens":..., "output_tokens":..., "mean":[15.02, ...]}
                if (root.TryGetProperty("mean", out var meanArray))
                {
                    int count = meanArray.GetArrayLength();
                    var lastDate = request.Timestamps.LastOrDefault();
                    if (lastDate == default) lastDate = DateTime.Today;

                    for (int i = 0; i < count; i++)
                    {
                        var targetDate = lastDate.AddDays(i + 1);
                        var val = meanArray[i].GetDecimal();
                        
                        points.Add(new ForecastPoint { Date = targetDate, Value = Math.Round(val, 2) });
                    }
                }

                return points;
            }
            catch (Exception ex)
            {
                // No local fallback — surface the failure so the caller (ForecastController)
                // logs it and returns a graceful "forecast unavailable" response.
                _logger.LogError(ex, "Nixtla TimeGPT forecast request failed.");
                throw;
            }
        }
    }
}
