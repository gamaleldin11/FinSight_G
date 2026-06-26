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

            
            await _emailService.SendEmailAsync(
                    user.Email,
                    $"🚨 {alert.AlertType} Alert - {alert.Severity}",
                    $@"
                        <h2>New Updated Alert</h2>
                        <p><b>Type:</b> {alert.AlertType}</p>
                        <p><b>Severity:</b> {alert.Severity}</p>
                        <p><b>Message:</b> {alert.Message}</p>
                        <p><b>Suggested Action:</b> {alert.SuggestedAction}</p>
                        <p><b>Time:</b> {alert.CreatedAt}</p>
                        ");
            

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
