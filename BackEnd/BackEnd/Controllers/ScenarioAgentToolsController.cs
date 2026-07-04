using BackEnd.Context;
using BackEnd.Infrastructure.Security;
using BackEnd.Models.Scenarios;
using BackEnd.Services.Scenarios;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace BackEnd.Controllers
{
    /// <summary>
    /// Endpoints called by the scenario Langflow agent's tool components.
    /// URLs are hardcoded in the Langflow flow — do not change these paths.
    /// Authenticated by the shared webhook secret (no JWT — these are agent calls).
    /// </summary>
    [ApiController]
    [WebhookSecret]
    public class ScenarioAgentToolsController : ControllerBase
    {
        private readonly FinSightContext _context;
        private readonly IScenarioForecastService _forecastService;
        private readonly ILogger<ScenarioAgentToolsController> _logger;

        public ScenarioAgentToolsController(
            FinSightContext context,
            IScenarioForecastService forecastService,
            ILogger<ScenarioAgentToolsController> logger)
        {
            _context = context;
            _forecastService = forecastService;
            _logger = logger;
        }

        // GET /api/scenario-context/{scenarioId}/summary
        [HttpGet("api/scenario-context/{scenarioId:int}/summary")]
        public async Task<IActionResult> GetScenarioSummary(int scenarioId)
        {
            var scenario = await _context.Scenarios
                .Include(s => s.Events)
                .FirstOrDefaultAsync(s => s.Id == scenarioId);

            if (scenario == null) return NotFound();

            // Reuse the same ITI company-context pattern as ContextController.GetCompanySummary
            // ITI is the only company — resolve the first non-deleted company record
            var company = await _context.Companies
                .Where(c => !c.IsDeleted)
                .OrderBy(c => c.CompanyId)
                .FirstOrDefaultAsync();

            decimal cashBalance = company?.CashBalance ?? 0m;
            decimal safetyThreshold = company?.CashThreshold ?? 0m;

            // Find the active investor event (InvestmentEquity only for ITI, IsActive == true)
            var activeInvestorEvent = scenario.Events.FirstOrDefault(e =>
                e.IsActive &&
                e.EventType == ScenarioEventType.InvestmentEquity);

            return Ok(new
            {
                cashBalance,
                safetyThreshold,
                scenarioId = scenario.Id,
                scenarioName = scenario.Name,
                scenarioType = scenario.ScenarioType.ToString(),
                activeInvestorOption = activeInvestorEvent?.Label
            });
        }

        // GET /api/scenario-context/{scenarioId}/forecast
        [HttpGet("api/scenario-context/{scenarioId:int}/forecast")]
        public async Task<IActionResult> GetScenarioForecast(int scenarioId)
        {
            var scenario = await _context.Scenarios.FindAsync(scenarioId);
            if (scenario == null) return NotFound();

            // Return the most recent forecast for this scenario, or build one if none exists
            var existing = await _context.ScenarioForecasts
                .Where(sf => sf.ScenarioId == scenarioId)
                .OrderByDescending(sf => sf.CreatedAt)
                .FirstOrDefaultAsync();

            ScenarioForecast forecast;
            if (existing != null)
            {
                forecast = existing;
            }
            else
            {
                try
                {
                    forecast = await _forecastService.BuildScenarioForecastAsync(scenarioId);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to build scenario forecast for {ScenarioId}", scenarioId);
                    return StatusCode(500, new { error = "Could not build scenario forecast." });
                }
            }

            // Deserialize to return structured daily balances
            var dailyBalances = JsonSerializer.Deserialize<object>(forecast.DailyBalancesJson);
            return Ok(new
            {
                scenarioForecastId = forecast.Id,
                dailyBalances
            });
        }

        // POST /api/webhooks/langflow/scenario-results
        // IMPORTANT: This endpoint writes ONLY to ScenarioResults and ScenarioAlerts.
        // It NEVER touches the production Alerts table.
        [HttpPost("api/webhooks/langflow/scenario-results")]
        public async Task<IActionResult> ReceiveScenarioResults([FromBody] ScenarioResultWebhookPayload payload)
        {
            // Validate — reject with 400 rather than throwing
            if (payload == null)
                return BadRequest(new { error = "Payload is required." });

            if (payload.ScenarioForecastId <= 0)
                return BadRequest(new { error = "scenarioForecastId is required and must be > 0." });

            if (payload.Alerts == null)
                return BadRequest(new { error = "alerts array is required (may be empty but must not be null)." });

            if (string.IsNullOrWhiteSpace(payload.AIExplanation))
                return BadRequest(new { error = "aiExplanation is required." });

            // Verify the ScenarioForecast exists
            var forecastExists = await _context.ScenarioForecasts
                .AnyAsync(sf => sf.Id == payload.ScenarioForecastId);
            if (!forecastExists)
                return NotFound(new { error = $"ScenarioForecast {payload.ScenarioForecastId} not found." });

            // Build ScenarioResult + child ScenarioAlerts — NEVER touching Alerts table
            var result = new ScenarioResult
            {
                ScenarioForecastId = payload.ScenarioForecastId,
                ScenarioId = payload.ScenarioId,
                AIExplanation = payload.AIExplanation,
                CreatedAt = DateTime.UtcNow,
                Alerts = payload.Alerts.Select(a => new ScenarioAlert
                {
                    AlertType = Enum.TryParse<ScenarioAlertType>(a.AlertType, ignoreCase: true, out var aType)
                        ? aType : ScenarioAlertType.ThresholdBreach,
                    Severity = Enum.TryParse<ScenarioAlertSeverity>(a.Severity, ignoreCase: true, out var sev)
                        ? sev : ScenarioAlertSeverity.Medium,
                    Message = a.Message ?? string.Empty,
                    SuggestedAction = a.SuggestedAction ?? string.Empty,
                    CreatedAt = DateTime.UtcNow
                }).ToList()
            };

            _context.ScenarioResults.Add(result);
            await _context.SaveChangesAsync();

            _logger.LogInformation(
                "Received scenario results for ForecastId {ForecastId}: {AlertCount} alerts.",
                payload.ScenarioForecastId, result.Alerts.Count);

            return Ok(new { success = true });
        }
    }

    // ─── Payload DTOs ──────────────────────────────────────────────────────────────

    public class ScenarioResultWebhookPayload
    {
        public int ScenarioForecastId { get; set; }
        public int ScenarioId { get; set; }
        public string AIExplanation { get; set; } = string.Empty;
        public string? AlertType { get; set; } // top-level, optional
        public ScenarioAlertWebhookDto[]? Alerts { get; set; }
    }

    public class ScenarioAlertWebhookDto
    {
        public string AlertType { get; set; } = string.Empty;
        public string Severity { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string SuggestedAction { get; set; } = string.Empty;
    }
}
