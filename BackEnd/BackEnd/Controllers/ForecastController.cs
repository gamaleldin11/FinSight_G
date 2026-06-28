using System.Security.Claims;
using BackEnd.Context;
using BackEnd.DTOs.Queries;
using BackEnd.Models;
using BackEnd.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BackEnd.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class ForecastController : ControllerBase
    {
        private readonly FinSightContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ForecastingJob _forecastingJob;
        private readonly ILLMService _llmService;

        public ForecastController(
            FinSightContext context,
            UserManager<ApplicationUser> userManager,
            ForecastingJob forecastingJob,
            ILLMService llmService)
        {
            _context = context;
            _userManager = userManager;
            _forecastingJob = forecastingJob;
            _llmService = llmService;
        }

        [HttpGet("latest")]
        public async Task<IActionResult> GetLatestForecast()
        {
            var user = await GetCurrentUserAsync();
            if (user == null)
            {
                return Unauthorized();
            }

            if (user.CompanyId == null)
            {
                return BadRequest("The current user is not associated with any company.");
            }

            var forecast = await _context.Forecasts
                .AsNoTracking()
                .Where(item => item.CompanyId == user.CompanyId && !item.IsDeleted)
                .OrderByDescending(item => item.ForecastDate)
                .ThenByDescending(item => item.CreatedAt)
                .Select(item => new ForecastSummaryDTO
                {
                    ForecastDate = item.ForecastDate,
                    Cash30Days = item.Cash30Days,
                    Cash60Days = item.Cash60Days,
                    Cash90Days = item.Cash90Days,
                    Revenue30Days = item.Revenue30Days,
                    Expense30Days = item.Expense30Days,
                    RiskLevel = item.RiskLevel.ToString(),
                    AIExplanation = item.AIExplanation,
                    HistoricalPoints = item.DataPoints.Where(dp => !dp.IsPredicted).OrderBy(dp => dp.Date).Select(dp => new ForecastDataPointDto { Date = dp.Date, Value = dp.Value }).ToList(),
                    PredictedPoints = item.DataPoints.Where(dp => dp.IsPredicted).OrderBy(dp => dp.Date).Select(dp => new ForecastDataPointDto { Date = dp.Date, Value = dp.Value }).ToList()
                })
                .FirstOrDefaultAsync();

            if (forecast == null)
            {
                return NotFound("No forecast data is available yet.");
            }

            return Ok(forecast);
        }

        [HttpPost("generate")]
        public async Task<IActionResult> GenerateForecast()
        {
            var user = await GetCurrentUserAsync();
            if (user == null)
            {
                return Unauthorized();
            }

            await EnsureUserCompanyAsync(user);
            await _forecastingJob.ExecuteAsync();

            return await GetLatestForecast();
        }

        private async Task<ApplicationUser?> GetCurrentUserAsync()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
            {
                return null;
            }

            return await _userManager.FindByIdAsync(userId);
        }

        private async Task EnsureUserCompanyAsync(ApplicationUser user)
        {
            if (user.CompanyId != null)
            {
                return;
            }

            var company = new Company
            {
                Name = $"{user.FullName}'s Company",
                Industry = "General",
                EmployeeCount = 1,
                Description = "Default company profile",
                CashBalance = 10000,
                CashThreshold = 3000,
                CreatedBy = user.UserName ?? user.Email ?? "System",
                CreatedAt = DateTime.UtcNow,
                IsDeleted = false
            };

            await _context.Companies.AddAsync(company);
            await _context.SaveChangesAsync();

            user.CompanyId = company.CompanyId;
            user.ModifiedBy = user.UserName ?? user.Email ?? "System";
            user.ModifiedAt = DateTime.UtcNow;

            await _userManager.UpdateAsync(user);
        }

        public class ChatRequest
        {
            public string Message { get; set; } = string.Empty;
        }

        [HttpPost("chat")]
        public async Task<IActionResult> Chat([FromBody] ChatRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Message))
            {
                return BadRequest("Message cannot be empty.");
            }

            var user = await GetCurrentUserAsync();
            if (user == null)
            {
                return Unauthorized();
            }

            var company = await _context.Companies
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.CompanyId == user.CompanyId);

            var systemPrompt = $"You are FinSight CFO, an intelligent virtual CFO assistant for the company '{company?.Name ?? "My Company"}'. " +
                               $"Current cash balance: ${company?.CashBalance ?? 0:N2}, Safety Threshold: ${company?.CashThreshold ?? 0:N2}. " +
                               $"Provide a short, direct, highly professional answer to the user's financial question below. Answer using markdown:\n\nUser Question: {request.Message}";

            var result = await _llmService.GenerateInsightAsync(systemPrompt);

            return Ok(new { Response = result });
        }
    }
}
