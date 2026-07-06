using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using BackEnd.Configurations;
using BackEnd.Services;
using System.Net.Http.Headers;
using System.Text.Json;

namespace BackEnd.Infrastructure.HealthChecks
{
    public class GroqHealthCheck : IHealthCheck
    {
        private readonly HttpClient _httpClient;
        private readonly LLMSettings _settings;

        public GroqHealthCheck(HttpClient httpClient, IOptions<LLMSettings> settings)
        {
            _httpClient = httpClient;
            _settings = settings.Value;
        }

        public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
        {
            try
            {
                var request = new HttpRequestMessage(HttpMethod.Post, _settings.BaseUrl);
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _settings.ApiKey);
                
                var payload = new
                {
                    model = _settings.Model,
                    messages = new[] { new { role = "user", content = "ping" } },
                    max_tokens = 1
                };
                
                request.Content = new StringContent(JsonSerializer.Serialize(payload), System.Text.Encoding.UTF8, "application/json");

                var response = await _httpClient.SendAsync(request, cancellationToken);
                
                if (response.IsSuccessStatusCode)
                {
                    return HealthCheckResult.Healthy("Groq API is responding with dummy payload.");
                }

                return new HealthCheckResult(context.Registration.FailureStatus, $"Groq API responded with {response.StatusCode}");
            }
            catch (Exception ex)
            {
                return new HealthCheckResult(context.Registration.FailureStatus, "Groq API connection failed.", ex);
            }
        }
    }

    public class EndpointReachableHealthCheck : IHealthCheck
    {
        private readonly HttpClient _httpClient;
        private readonly string _endpointUrl;

        public EndpointReachableHealthCheck(HttpClient httpClient, string endpointUrl)
        {
            _httpClient = httpClient;
            _endpointUrl = endpointUrl;
        }

        public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(_endpointUrl)) 
                    return HealthCheckResult.Unhealthy("URL is missing.");

                // Send an empty POST request.
                // We accept client rejections (400, 401, 404, 405) as healthy because it proves the server is online.
                var request = new HttpRequestMessage(HttpMethod.Post, _endpointUrl);
                var response = await _httpClient.SendAsync(request, cancellationToken);

                // 500-level codes indicate a server crash, which is Unhealthy.
                if ((int)response.StatusCode >= 500)
                {
                    return new HealthCheckResult(context.Registration.FailureStatus, $"Endpoint returned server error {response.StatusCode}");
                }

                return HealthCheckResult.Healthy($"Endpoint is reachable. (Returned {response.StatusCode})");
            }
            catch (Exception ex)
            {
                return new HealthCheckResult(context.Registration.FailureStatus, "Endpoint is unreachable.", ex);
            }
        }
    }

    public class LangFlowHealthCheck : IHealthCheck
    {
        private readonly HttpClient _httpClient;
        private readonly string _endpointUrl;
        private readonly string _apiKey;

        public LangFlowHealthCheck(HttpClient httpClient, string endpointUrl, string apiKey)
        {
            _httpClient = httpClient;
            _endpointUrl = endpointUrl;
            _apiKey = apiKey;
        }

        public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(_endpointUrl)) 
                    return HealthCheckResult.Unhealthy("URL is missing.");

                var payload = new
                {
                    input_value = "ping",
                    input_type = "chat",
                    output_type = "chat"
                };

                var request = new HttpRequestMessage(HttpMethod.Post, _endpointUrl);
                if (!string.IsNullOrEmpty(_apiKey))
                {
                    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);
                    if (!request.Headers.Contains("x-api-key"))
                        request.Headers.Add("x-api-key", _apiKey);
                }

                request.Content = new StringContent(JsonSerializer.Serialize(payload), System.Text.Encoding.UTF8, "application/json");

                var response = await _httpClient.SendAsync(request, cancellationToken);
                
                if (response.IsSuccessStatusCode)
                {
                    return HealthCheckResult.Healthy("LangFlow processed the ping successfully.");
                }

                var body = await response.Content.ReadAsStringAsync();
                return new HealthCheckResult(context.Registration.FailureStatus, $"LangFlow failed with {response.StatusCode}: {body}");
            }
            catch (Exception ex)
            {
                return new HealthCheckResult(context.Registration.FailureStatus, "LangFlow connection failed.", ex);
            }
        }
    }
}
