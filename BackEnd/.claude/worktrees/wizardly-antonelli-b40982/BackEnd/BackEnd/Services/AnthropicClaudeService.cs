using System;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;

namespace BackEnd.Services
{
    public class LLMSettings
    {
        public string ApiKey { get; set; } = string.Empty;
        public string Model { get; set; } = "claude-3-5-sonnet-20240620";
        public string BaseUrl { get; set; } = "https://api.anthropic.com/v1/messages";
    }

    public class AnthropicClaudeService : ILLMService
    {
        private readonly HttpClient _httpClient;
        private readonly LLMSettings _settings;

        public AnthropicClaudeService(HttpClient httpClient, IOptions<LLMSettings> settings)
        {
            _httpClient = httpClient;
            _settings = settings.Value;
        }

        public async Task<string> GenerateInsightAsync(string prompt)
        {
            var apiKey = _settings.ApiKey;
            var baseUrl = string.IsNullOrEmpty(_settings.BaseUrl) ? "https://api.anthropic.com/v1/messages" : _settings.BaseUrl;
            var model = string.IsNullOrEmpty(_settings.Model) ? "claude-3-5-sonnet-20240620" : _settings.Model;

            // Fallback for development if API key is not provided
            if (string.IsNullOrWhiteSpace(apiKey) || apiKey.Equals("YOUR_CLAUDE_API_KEY", StringComparison.OrdinalIgnoreCase))
            {
                return GetMockInsight(prompt);
            }

            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, baseUrl);
                request.Headers.Add("x-api-key", apiKey);
                request.Headers.Add("anthropic-version", "2023-06-01");

                var requestBody = new
                {
                    model = model,
                    max_tokens = 1024,
                    messages = new[]
                    {
                        new { role = "user", content = prompt }
                    }
                };

                var jsonContent = JsonSerializer.Serialize(requestBody);
                request.Content = new StringContent(jsonContent, Encoding.UTF8, "application/json");

                var response = await _httpClient.SendAsync(request);
                response.EnsureSuccessStatusCode();

                var responseBody = await response.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(responseBody);
                var root = doc.RootElement;

                if (root.TryGetProperty("content", out var contentArray) && 
                    contentArray.ValueKind == JsonValueKind.Array && 
                    contentArray.GetArrayLength() > 0)
                {
                    var firstContent = contentArray[0];
                    if (firstContent.TryGetProperty("text", out var textProp))
                    {
                        return textProp.GetString() ?? string.Empty;
                    }
                }

                return responseBody;
            }
            catch (Exception ex)
            {
                // Graceful fallback to mock on exception so background jobs don't break during dev
                return $"[Simulated Claude response (API error: {ex.Message})]\n\n" + GetMockInsight(prompt);
            }
        }

        private string GetMockInsight(string prompt)
        {
            // Parse prompt details to make the mock response contextual
            string companyName = "the company";
            if (prompt.Contains("forecast for"))
            {
                int start = prompt.IndexOf("forecast for") + "forecast for".Length;
                int end = prompt.IndexOf(":", start);
                if (end > start)
                {
                    companyName = prompt.Substring(start, end - start).Trim();
                }
            }

            bool hasHighRisk = prompt.Contains("High");
            bool hasMediumRisk = prompt.Contains("Medium");

            if (hasHighRisk)
            {
                return $"**CFO Alert for {companyName}: Critical Cash Flow Risk Detected**\n\n" +
                       "Our 90-day cash flow projection shows that your cash balance is predicted to fall below your specified minimum threshold within the next 30 days. This is primarily driven by high operating expenses relative to projected accounts receivable collection speeds.\n\n" +
                       "**Recommended Actions:**\n" +
                       "1. **Defer Non-Essential AP:** Pause discretionary spending and renegotiate payment terms on large supplier bills.\n" +
                       "2. **Accelerate AR Collection:** Send automated payment reminders to clients with outstanding invoices due in the next 15 days.\n" +
                       "3. **Line of Credit:** Prepare to draw down on short-term working capital if balances breach safety levels.";
            }

            if (hasMediumRisk)
            {
                return $"**CFO Report for {companyName}: Moderate Trend Warnings**\n\n" +
                       "Your cash flow is predicted to dip slightly below threshold levels between Day 30 and Day 90. This indicates a minor liquidity gap that is manageable if addressed proactively.\n\n" +
                       "**Recommended Actions:**\n" +
                       "1. **Follow up on receivables:** Contact key accounts with overdue or pending invoices to verify payout dates.\n" +
                       "2. **Optimize Fixed Costs:** Look into variable alternatives for operational software subscriptions.";
            }

            return $"**CFO Analysis for {companyName}: Healthy Cash Position**\n\n" +
                   "Cash reserves are projected to remain well above the defined safety threshold for the next 90 days. Revenue trends remain stable, and expenses are matching seasonal patterns.\n\n" +
                   "**Recommended Actions:**\n" +
                   "1. **Surplus Allocation:** Consider investing excess cash in high-yield short-term treasury bills to earn passive returns.\n" +
                   "2. **Strategic Reinvestment:** Plan capital deployment for marketing or inventory expansions to support continued growth.";
        }
    }
}
