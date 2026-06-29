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
            // Call LangFlow RAG chat flow — it fetches forecasts + alerts itself via API Request nodes
            string aiResponse;
            try
            {
                aiResponse = await _langFlow.AskRagChatAsync(question, sessionId);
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