using System;
using System.Security.Claims;
using System.Threading.Tasks;
using BackEnd.Context;
using BackEnd.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BackEnd.Controllers
{
    [ApiController]
    [Route("api/chat")]
    [Authorize]
    public class ChatController : ControllerBase
    {
        private readonly IChatService _chatService;
        private readonly FinSightContext _context;

        public ChatController(IChatService chatService, FinSightContext context)
        {
            _chatService = chatService;
            _context = context;
        }

        /// <summary>
        /// Send a question to the RAG AI assistant. Returns the AI answer and persists to ChatHistory.
        /// </summary>
        [HttpPost("ask")]
        public async Task<IActionResult> Ask([FromBody] ChatAskRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Question))
                return BadRequest(new { error = "Question cannot be empty." });

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            // Resolve companyId from the authenticated user
            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null || user.CompanyId == null)
                return BadRequest(new { error = "User is not associated with a company." });

            var companyId = user.CompanyId.Value;
            var sessionId = string.IsNullOrWhiteSpace(request.SessionId)
                ? Guid.NewGuid().ToString()
                : request.SessionId;

            var answer = await _chatService.AskAsync(companyId, userId, sessionId, request.Question);

            return Ok(new ChatAskResponse
            {
                Answer = answer,
                SessionId = sessionId,
                Timestamp = DateTime.UtcNow
            });
        }

        /// <summary>
        /// Retrieve chat history for the current user's company, optionally filtered by session.
        /// </summary>
        [HttpGet("history")]
        public async Task<IActionResult> GetHistory([FromQuery] string? sessionId = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);

            if (user?.CompanyId == null)
                return BadRequest(new { error = "User is not associated with a company." });

            var query = _context.ChatHistories
                .Where(ch => ch.CompanyId == user.CompanyId && !ch.IsDeleted);

            if (!string.IsNullOrWhiteSpace(sessionId))
                query = query.Where(ch => ch.SessionId == sessionId);

            var total = await query.CountAsync();

            var items = await query
                .OrderByDescending(ch => ch.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(ch => new
                {
                    ch.ChatId,
                    ch.SessionId,
                    ch.Question,
                    ch.AIResponse,
                    ch.CreatedAt
                })
                .ToListAsync();

            return Ok(new { total, page, pageSize, items });
        }
    }

    public class ChatAskRequest
    {
        public string Question { get; set; } = string.Empty;
        /// <summary>
        /// Optional. Pass the same SessionId to group messages into one conversation thread.
        /// If omitted, a new session is created.
        /// </summary>
        public string? SessionId { get; set; }
    }

    public class ChatAskResponse
    {
        public string Answer { get; set; } = string.Empty;
        public string SessionId { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; }
    }
}