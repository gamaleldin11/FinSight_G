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
        private readonly ILogger<ForecastController> _logger;

        public ForecastController(
            FinSightContext context,
            UserManager<ApplicationUser> userManager,
            ForecastingJob forecastingJob,
            ILLMService llmService,
            ILogger<ForecastController> logger)
        {
            _context = context;
            _userManager = userManager;
            _forecastingJob = forecastingJob;
            _llmService = llmService;
            _logger = logger;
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
                // Projects DataPoints into two collections (historical + predicted) in one query;
                // split it so EF issues separate queries instead of a cartesian join (EF20504).
                .AsSplitQuery()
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

        [Authorize(Roles = "Owner")] // running a forecast is an Owner action; accountants read only
        [HttpPost("generate")]
        public async Task<IActionResult> GenerateForecast()
        {
            var user = await GetCurrentUserAsync();
            if (user == null)
            {
                return Unauthorized();
            }

            await EnsureUserCompanyAsync(user);

            try
            {
                await _forecastingJob.ExecuteAsync(user.CompanyId);
            }
            catch (Exception ex)
            {
                // e.g. the Nixtla forecasting service is unavailable. Log and degrade gracefully
                // instead of surfacing a raw 500 with no diagnostic.
                _logger.LogError(ex, "Forecast generation failed for company {CompanyId}", user.CompanyId);
                return StatusCode(StatusCodes.Status503ServiceUnavailable,
                    new { message = "Forecast generation is temporarily unavailable. Please try again later." });
            }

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
                CashThreshold = 30000,
                CreatedBy = user.UserName ?? user.Email ?? "System",
                CreatedAt = DateTime.UtcNow,
                IsDeleted = false
            };

            await _context.Companies.AddAsync(company);
            await _context.SaveChangesAsync();

            // Seed own unique, non-overlapping transaction history based on the template (Company 789)
            var templateTransactions = await _context.Transactions
                .Where(t => t.CompanyId == 789 && !t.IsDeleted)
                .ToListAsync();

            if (templateTransactions.Any())
            {
                var random = new Random();
                var companyTransactions = templateTransactions.Select(t => new Transaction
                {
                    CompanyId = company.CompanyId,
                    Date = t.Date,
                    Amount = Math.Round(t.Amount * (decimal)(0.85 + random.NextDouble() * 0.3), 2), // Unique +/- 15% variation
                    Type = t.Type,
                    Category = t.Category,
                    Description = t.Description,
                    VendorCustomer = t.VendorCustomer,
                    Balance = t.Balance,
                    CostBehavior = t.CostBehavior,
                    AccountNumber = t.AccountNumber,
                    CreatedBy = user.UserName ?? user.Email ?? "System",
                    CreatedAt = DateTime.UtcNow,
                    IsDeleted = false
                }).ToList();

                await _context.Transactions.AddRangeAsync(companyTransactions);
                await _context.SaveChangesAsync();
            }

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
