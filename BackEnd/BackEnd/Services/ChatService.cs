using System;
using System.Linq;
using System.Threading.Tasks;
using BackEnd.Context;
using BackEnd.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace BackEnd.Services
{
    public class ChatService : IChatService
    {
        private readonly FinSightContext _context;
        private readonly ILangFlowOrchestratorClient _langFlow;
        private readonly ILogger<ChatService> _logger;

        public ChatService(FinSightContext context, ILangFlowOrchestratorClient langFlow, ILogger<ChatService> logger)
        {
            _context = context;
            _langFlow = langFlow;
            _logger = logger;
        }

        public async Task<string> AskAsync(int companyId, string userId, string sessionId, string question)
        {
            // 1. Fetch Company Context
            var company = await _context.Companies
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.CompanyId == companyId);

            // 2. Fetch Top 10 Active Alerts (Limiting to prevent token bloat)
            var unreadAlerts = await _context.Alerts
                .AsNoTracking()
                .Where(a => a.CompanyId == companyId && !a.IsDeleted && !a.IsRead)
                .OrderByDescending(a => a.CreatedAt)
                .Take(10)
                .Select(a => new { a.Severity, a.Message, a.SuggestedAction })
                .ToListAsync();

            var alertsJson = System.Text.Json.JsonSerializer.Serialize(unreadAlerts);

            // 3. Fetch the most recent Forecast (Limiting to prevent token bloat)
            var latestForecast = await _context.Forecasts
                .AsNoTracking()
                .Where(f => f.CompanyId == companyId && !f.IsDeleted)
                .OrderByDescending(f => f.CreatedAt)
                .Select(f => new { f.Cash30Days, f.Cash60Days, f.Cash90Days, RiskLevel = f.RiskLevel.ToString() })
                .FirstOrDefaultAsync();
                
            var forecastData = latestForecast != null ? System.Text.Json.JsonSerializer.Serialize(latestForecast) : "No active forecast available.";

            // 4. Build Enriched Prompt
            var enrichedPrompt = $@"
[COMPANY FINANCIAL CONTEXT]
Company Name: {company?.Name}
Industry: {company?.Industry}
Cash Balance: {company?.CashBalance:C}
Safety Threshold: {company?.CashThreshold:C}

[ACTIVE UNREAD ALERTS (Latest 10)]
{alertsJson}

[90-DAY FORECAST DATA]
{forecastData}

[USER QUESTION]
{question}
";

            string aiResponse;
            try
            {
                // Send the enriched prompt to LangFlow
                aiResponse = await _langFlow.AskRagChatAsync(enrichedPrompt, sessionId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "LangFlow RAG chat failed for company {CompanyId}", companyId);
                aiResponse = "I'm sorry, I could not process your request at this time.";
            }

            // Persist to ChatHistory
            var chat = new ChatHistory
            {
                CompanyId = companyId,
                CreatedByUserId = userId,
                SessionId = sessionId,
                Question = question.Length > 500 ? question[..500] : question,
                AIResponse = aiResponse.Length > 2000 ? aiResponse[..2000] : aiResponse,
                CreatedBy = userId,
                CreatedAt = DateTime.UtcNow,
                IsDeleted = false
            };

            await _context.ChatHistories.AddAsync(chat);
            await _context.SaveChangesAsync();

            return aiResponse;
        }
    }
}