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

            // Fallback for development if API key is not configured
            //if (string.IsNullOrWhiteSpace(apiKey) || apiKey.Equals("YOUR_NIXTLA_API_KEY", StringComparison.OrdinalIgnoreCase))
            //{
            //    return SimulateForecast(request);
            //}

            //try
            //{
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

                //if (points.Count == 0)
                //{
                //    // If parsing failed or schema didn't match, return simulation with warning log
                //    return SimulateForecast(request);
                //}

                return points;
            //}
            //catch (Exception ex)
            //{
            //    _logger.LogWarning($"Nixtla API call failed: {ex.Message}. Falling back to local simulation.");
            //    // Fallback to simulation during local testing if API fails
            //    //return SimulateForecast(request);
            //}
        }

        /// <summary>
        /// Simulates a forecast when the external API is unavailable or unconfigured.
        /// Uses linear trend and seasonal components to mock predictions.
        /// </summary>
//        private List<ForecastPoint> SimulateForecast(ForecastRequest request)
//        {
//            var points = new List<ForecastPoint>();
//            var lastDate = request.Timestamps.LastOrDefault();
//            if (lastDate == default) lastDate = DateTime.Today;

//            var lastValue = request.Values.LastOrDefault();
//            if (lastValue == default) lastValue = 10000;

//            // Calculate basic trend regression slope from the last 15 items if available
//            decimal slope = 0;
//            if (request.Values.Count >= 2)
//            {
//                var subset = request.Values.TakeLast(15).ToList();
//                decimal deltaSum = 0;
//                for (int i = 1; i < subset.Count; i++)
//                {
//                    deltaSum += (subset[i] - subset[i - 1]);
//                }
//                slope = deltaSum / (subset.Count - 1);
                
//                // Bound slope to prevent runaway simulation
//                decimal maxSlopeBound = lastValue * 0.01m; // 1% per day max
//                if (Math.Abs(slope) > maxSlopeBound)
//                {
//                    slope = Math.Sign(slope) * maxSlopeBound;
//                }
//            }

//            // Generate forecasted points with trend and weekly season (sine wave)
//            for (int i = 1; i <= request.Horizon; i++)
//            {
//                var targetDate = lastDate.AddDays(i);
                
//                // Add linear trend + seasonal weekly cycles (sine wave)
//                double seasonality = Math.Sin(2 * Math.PI * i / 7.0) * (double)(lastValue * 0.03m); // 3% variance
//                decimal predictedValue = lastValue + (slope * i) + (decimal)seasonality;

//                // Ensure cash forecast doesn't go below absolute zero unless negative cash is expected
//                if (predictedValue < 0) predictedValue = 0;

//                points.Add(new ForecastPoint
//                {
//                    Date = targetDate,
//                    Value = Math.Round(predictedValue, 2)
//                });
//            }

//            return points;
//        }
    }
}
