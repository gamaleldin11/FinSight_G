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
        private readonly IWebHostEnvironment _environment;

        public AlertsController(
            FinSightContext context,
            UserManager<ApplicationUser> userManager, IEmailService emailService,
            IWebHostEnvironment environment)
        {
            _context = context;
            _userManager = userManager;
            _emailService = emailService;
            _environment = environment;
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
        [HttpPost("seed")]
        public async Task<IActionResult> SeedTestAlerts()
        {
            // Demo/test-data helper only — never expose in production.
            if (!_environment.IsDevelopment())
                return NotFound();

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
        // POST: api/alerts/{id}/send-email
        // Sends an alert notification email to the current user
        // =========================================================
        [HttpPost("{id}/send-email")]
        public async Task<IActionResult> SendAlertEmail(int id)
        {
            var user = await GetCurrentUserAsync();
            if (user == null)
                return Unauthorized();

            if (user.CompanyId == null)
                return BadRequest("The current user is not associated with any company.");

            if (string.IsNullOrWhiteSpace(user.Email))
                return BadRequest("The current user does not have an email address configured.");

            var alert = await _context.Alerts
                .FirstOrDefaultAsync(a =>
                    a.AlertId == id &&
                    !a.IsDeleted &&
                    a.CompanyId == user.CompanyId.Value);

            if (alert == null)
                return NotFound(new { message = "Alert not found." });

            var severityLabel = alert.Severity.ToString();
            var icon = alert.Severity == AlertSeverity.Critical ? "🚨" : "⚠️";
            var borderColor = alert.Severity == AlertSeverity.Critical ? "#ef4444" : "#f59e0b";
            var badgeBg = alert.Severity == AlertSeverity.Critical ? "#ef4444" : "#f59e0b";

            var subject = $"{icon} FinSight {severityLabel} Alert";

            var body = $@"
<!DOCTYPE html>
<html>
<head><meta charset='utf-8'></head>
<body style='margin:0;padding:0;background:#0f172a;font-family:Inter,sans-serif;'>
  <table width='100%' cellpadding='0' cellspacing='0'>
    <tr><td align='center' style='padding:40px 16px;'>
      <table width='560' cellpadding='0' cellspacing='0' style='background:#1e293b;border-radius:16px;border:1px solid {borderColor};overflow:hidden;'>
        <tr>
          <td style='background:linear-gradient(135deg,#0f172a,#1e293b);padding:32px 32px 24px;border-bottom:1px solid #334155;'>
            <p style='margin:0 0 8px;font-size:13px;color:#94a3b8;letter-spacing:1px;text-transform:uppercase;'>FinSight Financial Intelligence</p>
            <h1 style='margin:0;font-size:22px;color:#f1f5f9;font-weight:700;'>{icon} {severityLabel} Alert</h1>
          </td>
        </tr>
        <tr>
          <td style='padding:28px 32px;'>
            <table width='100%' cellpadding='0' cellspacing='0'>
              <tr>
                <td style='padding-bottom:20px;'>
                  <span style='display:inline-block;background:{badgeBg};color:#fff;font-size:11px;font-weight:700;letter-spacing:1px;text-transform:uppercase;padding:4px 12px;border-radius:20px;'>{severityLabel}</span>
                </td>
              </tr>
              <tr>
                <td style='padding-bottom:16px;'>
                  <p style='margin:0 0 6px;font-size:11px;color:#64748b;text-transform:uppercase;letter-spacing:0.8px;font-weight:600;'>Alert Message</p>
                  <p style='margin:0;font-size:15px;color:#e2e8f0;line-height:1.6;'>{alert.Message}</p>
                </td>
              </tr>
              {(string.IsNullOrWhiteSpace(alert.SuggestedAction) ? "" : $@"
              <tr>
                <td style='padding-bottom:16px;'>
                  <div style='background:#0f172a;border-left:3px solid #06b6d4;border-radius:0 8px 8px 0;padding:14px 16px;'>
                    <p style='margin:0 0 6px;font-size:11px;color:#64748b;text-transform:uppercase;letter-spacing:0.8px;font-weight:600;'>Recommended Action</p>
                    <p style='margin:0;font-size:14px;color:#cbd5e1;line-height:1.6;'>{alert.SuggestedAction}</p>
                  </div>
                </td>
              </tr>")}
              <tr>
                <td>
                  <p style='margin:0;font-size:12px;color:#475569;'>Detected: {GetDetectedAgo(alert.CreatedAt)} &nbsp;·&nbsp; {alert.CreatedAt:dd MMM yyyy, HH:mm} UTC</p>
                </td>
              </tr>
            </table>
          </td>
        </tr>
        <tr>
          <td style='padding:16px 32px 28px;border-top:1px solid #334155;'>
            <p style='margin:0;font-size:12px;color:#475569;'>This email was sent automatically by <strong style='color:#94a3b8;'>FinSight</strong> because you have a {severityLabel.ToLower()} alert that requires attention. Log in to your dashboard to take action.</p>
          </td>
        </tr>
      </table>
    </td></tr>
  </table>
</body>
</html>";

            try
            {
                await _emailService.SendEmailAsync(user.Email, subject, body);
                return Ok(new { message = "Alert email sent successfully." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Failed to send email.", detail = ex.Message });
            }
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
