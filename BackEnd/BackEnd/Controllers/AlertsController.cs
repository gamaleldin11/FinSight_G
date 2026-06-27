using BackEnd.Context;
using BackEnd.DTOs;
using BackEnd.DTOs.Commands;
using BackEnd.Models;
using BackEnd.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace BackEnd.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/alerts")]
    public class AlertsController : ControllerBase
    {
        private readonly FinSightContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IEmailService _emailService;

        public AlertsController(
            FinSightContext context,
            UserManager<ApplicationUser> userManager, IEmailService emailService)
        {
            _context = context;
            _userManager = userManager;
            _emailService = emailService;
        }

        // =========================================================
        // GET: api/alerts
        // Returns ALL alerts (read + unread), except deleted,
        // only for the current user's company
        // =========================================================
        [HttpGet]
        public async Task<IActionResult> GetAllAlerts()
        {
            var user = await GetCurrentUserAsync();
            if (user == null)
                return Unauthorized();

            if (user.CompanyId == null)
                return BadRequest("The current user is not associated with any company.");

            var alerts = await _context.Alerts
                .Where(a => !a.IsDeleted && a.CompanyId == user.CompanyId.Value)
                .OrderByDescending(a => a.CreatedAt)
                .Select(a => new AlertResponseDto
                {
                    Id = a.AlertId,
                    Message = a.Message,
                    Severity = a.Severity.ToString(),
                    Recommendation = a.SuggestedAction,
                    IsRead = a.IsRead,
                    CreatedAt = a.CreatedAt,
                    DetectedAgo = GetDetectedAgo(a.CreatedAt)
                })
                .ToListAsync();



            return Ok(alerts);
        }

        // =========================================================
        // GET: api/alerts/unread
        // Returns only unread alerts for the current user's company
        // =========================================================
        [HttpGet("unread")]
        public async Task<IActionResult> GetUnreadAlerts()
        {
            var user = await GetCurrentUserAsync();
            if (user == null)
                return Unauthorized();

            if (user.CompanyId == null)
                return BadRequest("The current user is not associated with any company.");

            var alerts = await _context.Alerts
                .Where(a => !a.IsDeleted &&
                            !a.IsRead &&
                            a.CompanyId == user.CompanyId.Value)
                .OrderByDescending(a => a.CreatedAt)
                .Select(a => new AlertResponseDto
                {
                    Id = a.AlertId,
                    Message = a.Message,
                    Severity = a.Severity.ToString(),
                    Recommendation = a.SuggestedAction,
                    IsRead = a.IsRead,
                    CreatedAt = a.CreatedAt,
                    DetectedAgo = GetDetectedAgo(a.CreatedAt)
                })
                .ToListAsync();

            return Ok(alerts);
        }

        // =========================================================
        // PUT: api/alerts/{id}/read
        // Marks one alert as read for current user's company
        // =========================================================
        [HttpPut("{id}/read")]
        public async Task<IActionResult> MarkAsRead(int id)
        {
            var user = await GetCurrentUserAsync();
            if (user == null)
                return Unauthorized();

            if (user.CompanyId == null)
                return BadRequest("The current user is not associated with any company.");

            var alert = await _context.Alerts
                .FirstOrDefaultAsync(a =>
                    a.AlertId == id &&
                    !a.IsDeleted &&
                    a.CompanyId == user.CompanyId.Value);

            if (alert == null)
            {
                return NotFound(new { message = "Alert not found." });
            }

            if (alert.IsRead)
            {
                return Ok(new
                {
                    message = "Alert is already marked as read.",
                    alertId = alert.AlertId
                });
            }

            alert.IsRead = true;
            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Alert marked as read successfully.",
                alertId = alert.AlertId
            });
        }

        // =========================================================
        // POST: api/alerts/{id}/apply-recommendation
        // Apply the AI recommendation and mark the alert as handled
        // =========================================================
        [HttpPost("{id}/apply-recommendation")]
        public async Task<IActionResult> ApplyRecommendation(int id)
        {
            var user = await GetCurrentUserAsync();
            if (user == null)
                return Unauthorized();

            if (user.CompanyId == null)
                return BadRequest("The current user is not associated with any company.");

            var alert = await _context.Alerts
                .FirstOrDefaultAsync(a =>
                    a.AlertId == id &&
                    !a.IsDeleted &&
                    a.CompanyId == user.CompanyId.Value);

            if (alert == null)
            {
                return NotFound(new { message = "Alert not found." });
            }
            // TODO: add your business logic here
            if (string.IsNullOrWhiteSpace(alert.SuggestedAction))
            {
                return BadRequest(new { message = "This alert does not have an actionable recommendation." });
            }

            if (!alert.IsRead)
            {
                alert.IsRead = true;
            }

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Recommendation applied successfully.",
                alertId = alert.AlertId
            });
        }

        // =========================================================
        // POST: api/alerts/seed
        // Seeds a few test alerts for demo purposes
        // =========================================================
        [AllowAnonymous]
        [HttpPost("seed")]
        public async Task<IActionResult> SeedTestAlerts()
        {
            var companies = await _context.Companies.ToListAsync();
            if (!companies.Any()) return NotFound("No companies found.");

            var allAlerts = new List<Alert>();

            foreach(var company in companies)
            {
                allAlerts.AddRange(new List<Alert>
                {
                    new Alert
                    {
                        CompanyId = company.CompanyId,
                        Severity = AlertSeverity.Critical,
                        Message = "Critical Liquidity Warning: Cash balance projected to fall below $30,000 threshold in 14 days.",
                        SuggestedAction = "We recommend deferring the planned $15,000 equipment purchase to Q3 and following up on $8,500 in overdue receivables.",
                        IsRead = false,
                        IsDeleted = false,
                        CreatedAt = DateTime.UtcNow.AddHours(-2)
                    },
                    new Alert
                    {
                        CompanyId = company.CompanyId,
                        Severity = AlertSeverity.Warning,
                        Message = "Expense Anomaly Detected: Marketing spend increased by 45% compared to the 30-day average.",
                        SuggestedAction = "Review recent Google Ads billing. Consider capping daily budget to maintain 90-day runway.",
                        IsRead = false,
                        IsDeleted = false,
                        CreatedAt = DateTime.UtcNow.AddDays(-1)
                    },
                    new Alert
                    {
                        CompanyId = company.CompanyId,
                        Severity = AlertSeverity.Info,
                        Message = "Positive Cash Flow Trend: Revenue targets exceeded by 12% this week.",
                        SuggestedAction = "Consider transferring excess $5,000 to high-yield savings or reinvesting in inventory.",
                        IsRead = true,
                        IsDeleted = false,
                        CreatedAt = DateTime.UtcNow.AddDays(-3)
                    }
                });
            }

            await _context.Alerts.AddRangeAsync(allAlerts);
            await _context.SaveChangesAsync();

            return Ok(new { message = $"Seeded test alerts successfully for {companies.Count} companies." });
        }


        // =========================================================
        // Helper: Get current logged-in user
        // =========================================================
        private async Task<ApplicationUser?> GetCurrentUserAsync()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
                return null;

            return await _userManager.FindByIdAsync(userId);
        }

        // =========================================================
        // Helper: Human-readable "ago" text
        // =========================================================
        private static string GetDetectedAgo(DateTime createdAt)
        {
            var now = DateTime.UtcNow;
            var diff = now - createdAt;

            if (diff.TotalMinutes < 1)
                return "just now";

            if (diff.TotalMinutes < 60)
                return $"{(int)diff.TotalMinutes} min ago";

            if (diff.TotalHours < 24)
                return $"{(int)diff.TotalHours} hr ago";

            if (diff.TotalDays < 7)
                return $"{(int)diff.TotalDays} day(s) ago";

            return createdAt.ToString("dd MMM yyyy");
        }
    }
}

/*
using BackEnd.Context;
using BackEnd.DTOs;
using BackEnd.DTOs.Commands;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BackEnd.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/alerts")]
    public class AlertsController : ControllerBase
    {
        private readonly FinSightContext _context;

        public AlertsController(FinSightContext context)
        {
            _context = context;
        }

        // =========================================================
        // GET: api/alerts
        // Returns ALL alerts (read + unread), except deleted
        // =========================================================
        [HttpGet]
        public async Task<IActionResult> GetAllAlerts()
        {
            var alerts = await _context.Alerts
                .Where(a => !a.IsDeleted)
                .OrderByDescending(a => a.CreatedAt)
                .Select(a => new AlertResponseDto
                {
                    Id = a.AlertId,
                    Message = a.Message,
                    Severity = a.Severity.ToString(),   // Critical / Warning / Info
                    Recommendation = a.SuggestedAction,
                    IsRead = a.IsRead,
                    CreatedAt = a.CreatedAt,
                    DetectedAgo = GetDetectedAgo(a.CreatedAt)
                })
                .ToListAsync();

            return Ok(alerts);
        }

        // =========================================================
        // GET: api/alerts/unread
        // Returns only unread alerts
        // =========================================================
        [HttpGet("unread")]
        public async Task<IActionResult> GetUnreadAlerts()
        {
            var alerts = await _context.Alerts
                .Where(a => !a.IsDeleted && !a.IsRead)
                .OrderByDescending(a => a.CreatedAt)
                .Select(a => new AlertResponseDto
                {
                    Id = a.AlertId,
                    Message = a.Message,
                    Severity = a.Severity.ToString(),   // Critical / Warning / Info
                    Recommendation = a.SuggestedAction,
                    IsRead = a.IsRead,
                    CreatedAt = a.CreatedAt,
                    DetectedAgo = GetDetectedAgo(a.CreatedAt)
                })
                .ToListAsync();

            return Ok(alerts);
        }

        // =========================================================
        // PUT: api/alerts/{id}/read
        // Marks one alert as read
        // =========================================================
        [HttpPut("{id}/read")]
        public async Task<IActionResult> MarkAsRead(int id)
        {
            var alert = await _context.Alerts
                .FirstOrDefaultAsync(a => a.AlertId == id && !a.IsDeleted);

            if (alert == null)
            {
                return NotFound(new { message = "Alert not found." });
            }

            if (alert.IsRead)
            {
                return Ok(new
                {
                    message = "Alert is already marked as read.",
                    alertId = alert.AlertId
                });
            }

            alert.IsRead = true;
            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Alert marked as read successfully.",
                alertId = alert.AlertId
            });
        }

        // =========================================================
        // POST: api/alerts/{id}/apply-recommendation
        // Stub for recommendation action
        // =========================================================
        [HttpPost("{id}/apply-recommendation")]
        public async Task<IActionResult> ApplyRecommendation(int id)
        {
            var alert = await _context.Alerts
                .FirstOrDefaultAsync(a => a.AlertId == id && !a.IsDeleted);

            if (alert == null)
            {
                return NotFound(new { message = "Alert not found." });
            }

            // TODO: add your business logic here

            return Ok(new
            {
                message = "Recommendation applied successfully.",
                alertId = alert.AlertId
            });
        }

        // =========================================================
        // Helper
        // =========================================================
        private static string GetDetectedAgo(DateTime createdAt)
        {
            var now = DateTime.UtcNow;
            var diff = now - createdAt;

            if (diff.TotalMinutes < 1)
                return "just now";

            if (diff.TotalMinutes < 60)
                return $"{(int)diff.TotalMinutes} min ago";

            if (diff.TotalHours < 24)
                return $"{(int)diff.TotalHours} hr ago";

            if (diff.TotalDays < 7)
                return $"{(int)diff.TotalDays} day(s) ago";

            return createdAt.ToString("dd MMM yyyy");
        }
    }
}
*/
