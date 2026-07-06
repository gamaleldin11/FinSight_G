using BackEnd.Context;
using BackEnd.Models;
using BackEnd.Models.Scenarios;
using BackEnd.Services;
using BackEnd.Services.Scenarios;
using Hangfire;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BackEnd.Controllers
{
    [ApiController]
    [Route("api/scenarios")]
    [Authorize(Roles = "Owner")] // scenario simulation is an Owner-only strategic tool
    public class ScenariosController : ControllerBase
    {
        private readonly FinSightContext _context;
        private readonly IScenarioForecastService _forecastService;
        private readonly IScenarioLangFlowOrchestratorClient _langFlowClient;
        private readonly ITenantService _tenant;
        private readonly ILogger<ScenariosController> _logger;
        private readonly IBackgroundJobClient _backgroundJobs;

        public ScenariosController(
            FinSightContext context,
            IScenarioForecastService forecastService,
            IScenarioLangFlowOrchestratorClient langFlowClient,
            ITenantService tenant,
            ILogger<ScenariosController> logger,
            IBackgroundJobClient backgroundJobs)
        {
            _context = context;
            _forecastService = forecastService;
            _langFlowClient = langFlowClient;
            _tenant = tenant;
            _logger = logger;
            _backgroundJobs = backgroundJobs;
        }

        // POST /api/scenarios
        [HttpPost]
        public async Task<IActionResult> CreateScenario([FromBody] CreateScenarioDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var scenario = new Scenario
            {
                CompanyId = _tenant.CompanyId,
                Name = dto.Name,
                ScenarioType = dto.ScenarioType,
                Status = ScenarioStatus.Draft,
                HorizonDays = dto.HorizonDays ?? 90,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _context.Scenarios.Add(scenario);
            await _context.SaveChangesAsync();
            return CreatedAtAction(nameof(GetScenario), new { id = scenario.Id }, MapToDto(scenario));
        }

        // GET /api/scenarios/{id}
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetScenario(int id)
        {
            var scenario = await _context.Scenarios
                .Include(s => s.Events)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (scenario == null) return NotFound();
            return Ok(MapToDto(scenario));
        }

        // GET /api/scenarios
        [HttpGet]
        public async Task<IActionResult> GetAllScenarios()
        {
            var scenarios = await _context.Scenarios
                .Include(s => s.Events)
                .OrderByDescending(s => s.CreatedAt)
                .ToListAsync();

            return Ok(scenarios.Select(MapToDto));
        }

        // POST /api/scenarios/{id}/events
        [HttpPost("{id:int}/events")]
        public async Task<IActionResult> AddEvent(int id, [FromBody] CreateScenarioEventDto dto)
        {
            var scenario = await _context.Scenarios.FindAsync(id);
            if (scenario == null) return NotFound();

            var ev = new ScenarioEvent
            {
                ScenarioId = id,
                EventType = dto.EventType,
                Label = dto.Label,
                StartDate = dto.StartDate,
                EndDate = dto.EndDate,
                OneTimeAmount = dto.OneTimeAmount,
                RecurringAmount = dto.RecurringAmount,
                RecurringGrowthPct = dto.RecurringGrowthPct,
                IsActive = dto.IsActive ?? true,
                GroupKey = dto.GroupKey,
                CreatedAt = DateTime.UtcNow
            };

            _context.ScenarioEvents.Add(ev);
            scenario.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
            return Ok(MapEventToDto(ev));
        }

        // PATCH /api/scenarios/{id}/events/{eventId}
        [HttpPatch("{id:int}/events/{eventId:int}")]
        public async Task<IActionResult> PatchEvent(int id, int eventId, [FromBody] PatchScenarioEventDto dto)
        {
            var ev = await _context.ScenarioEvents
                .FirstOrDefaultAsync(e => e.Id == eventId && e.ScenarioId == id);
            if (ev == null) return NotFound();

            if (dto.EventType.HasValue)         ev.EventType = dto.EventType.Value;
            if (dto.Label != null)               ev.Label = dto.Label;
            if (dto.StartDate.HasValue)          ev.StartDate = dto.StartDate.Value;
            if (dto.EndDate.HasValue)            ev.EndDate = dto.EndDate.Value;
            if (dto.OneTimeAmount.HasValue)      ev.OneTimeAmount = dto.OneTimeAmount;
            if (dto.RecurringAmount.HasValue)    ev.RecurringAmount = dto.RecurringAmount;
            if (dto.RecurringGrowthPct.HasValue) ev.RecurringGrowthPct = dto.RecurringGrowthPct;
            if (dto.IsActive.HasValue)           ev.IsActive = dto.IsActive.Value;
            if (dto.GroupKey != null)            ev.GroupKey = dto.GroupKey;

            var scenario = await _context.Scenarios.FindAsync(id);
            if (scenario != null) scenario.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return Ok(MapEventToDto(ev));
        }

        // DELETE /api/scenarios/{id}/events/{eventId}
        [HttpDelete("{id:int}/events/{eventId:int}")]
        public async Task<IActionResult> DeleteEvent(int id, int eventId)
        {
            var ev = await _context.ScenarioEvents
                .FirstOrDefaultAsync(e => e.Id == eventId && e.ScenarioId == id);
            if (ev == null) return NotFound();

            _context.ScenarioEvents.Remove(ev);
            await _context.SaveChangesAsync();
            return NoContent();
        }

        // POST /api/scenarios/{id}/simulate
        [HttpPost("{id:int}/simulate")]
        public async Task<IActionResult> Simulate(int id)
        {
            var scenario = await _context.Scenarios.FindAsync(id);
            if (scenario == null) return NotFound();

            ScenarioForecast forecast;
            try
            {
                // 1. Build scenario forecast (reads real base forecast read-only)
                forecast = await _forecastService.BuildScenarioForecastAsync(id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to build scenario forecast for Scenario {Id}", id);
                return StatusCode(500, new { error = "Failed to build scenario forecast." });
            }

            // 2. Fire-and-forget — do NOT await; return 202 immediately
            _ = Task.Run(async () =>
            {
                await _langFlowClient.TriggerScenarioAnalysisAsync(id, forecast.Id);
            });

            // 3. Update status
            scenario.Status = ScenarioStatus.Simulated;
            scenario.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            // 4. Return 202 Accepted immediately
            return Accepted(new { scenarioForecastId = forecast.Id, status = "processing" });
        }

        // GET /api/scenarios/forecast/{scenarioForecastId}/result
        [HttpGet("forecast/{scenarioForecastId:int}/result")]
        public async Task<IActionResult> GetResult(int scenarioForecastId)
        {
            var result = await _context.ScenarioResults
                .Include(r => r.Alerts)
                .FirstOrDefaultAsync(r => r.ScenarioForecastId == scenarioForecastId);

            if (result == null)
                return NoContent(); // 204 — agent hasn't posted yet; frontend polls

            return Ok(new
            {
                result.ScenarioForecastId,
                result.ScenarioId,
                result.AIExplanation,
                Alerts = result.Alerts.OrderByDescending(a => a.Severity).Select(a => new
                {
                    AlertType = a.AlertType.ToString(),
                    Severity = a.Severity.ToString(),
                    a.Message,
                    a.SuggestedAction
                })
            });
        }

        // GET /api/scenarios/{id}/latest-result
        [HttpGet("{id:int}/latest-result")]
        public async Task<IActionResult> GetLatestResult(int id)
        {
            var result = await _context.ScenarioResults
                .Include(r => r.Alerts)
                .Where(r => r.ScenarioId == id)
                .OrderByDescending(r => r.CreatedAt)
                .FirstOrDefaultAsync();

            if (result == null) return NoContent();

            return Ok(new
            {
                result.ScenarioForecastId,
                result.ScenarioId,
                result.AIExplanation,
                Alerts = result.Alerts.OrderByDescending(a => a.Severity).Select(a => new
                {
                    AlertType = a.AlertType.ToString(),
                    Severity = a.Severity.ToString(),
                    a.Message,
                    a.SuggestedAction
                })
            });
        }

        // POST /api/scenarios/{id}/compare-investors
        [HttpPost("{id:int}/compare-investors")]
        public async Task<IActionResult> CompareInvestors(int id, [FromBody] CompareInvestorsDto dto)
        {
            if (dto.InvestorEventIds == null || dto.InvestorEventIds.Length == 0)
                return BadRequest("investorEventIds is required.");

            var scenario = await _context.Scenarios
                .Include(s => s.Events)
                .FirstOrDefaultAsync(s => s.Id == id);
            if (scenario == null) return NotFound();

            // Identify the group key from the first listed event
            var firstEvent = scenario.Events.FirstOrDefault(e => dto.InvestorEventIds.Contains(e.Id));
            if (firstEvent == null) return BadRequest("None of the provided event IDs belong to this scenario.");
            var groupKey = firstEvent.GroupKey;

            // All events in the same group
            var groupEvents = scenario.Events
                .Where(e => e.GroupKey == groupKey)
                .ToList();

            var results = new List<object>();

            foreach (var targetId in dto.InvestorEventIds)
            {
                var targetEvent = groupEvents.FirstOrDefault(e => e.Id == targetId);
                if (targetEvent == null) continue;

                // Temporarily flip IsActive for this trial:
                // Only the target is active within the group; events outside keep their state
                foreach (var gEv in groupEvents)
                    gEv.IsActive = (gEv.Id == targetId);

                await _context.SaveChangesAsync();

                ScenarioForecast forecast;
                try
                {
                    forecast = await _forecastService.BuildScenarioForecastAsync(id);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "CompareInvestors: failed to build forecast for event {EventId}", targetId);
                    continue;
                }

                _ = Task.Run(async () =>
                {
                    await _langFlowClient.TriggerScenarioAnalysisAsync(id, forecast.Id);
                });

                results.Add(new
                {
                    investorEventId = targetId,
                    label = targetEvent.Label,
                    scenarioForecastId = forecast.Id
                });
            }

            // Restore original IsActive state (all true by default for group events)
            // The comparison never permanently deactivates other options
            foreach (var gEv in groupEvents)
                gEv.IsActive = true;
            await _context.SaveChangesAsync();

            return Accepted(results);
        }

        // PATCH /api/scenarios/{id}/status
        [HttpPatch("{id:int}/status")]
        public async Task<IActionResult> UpdateStatus(int id, [FromBody] UpdateStatusDto dto)
        {
            var scenario = await _context.Scenarios
                .Include(s => s.Events)
                .FirstOrDefaultAsync(s => s.Id == id);
                
            if (scenario == null) return NotFound();

            if (!Enum.TryParse<ScenarioStatus>(dto.Status, ignoreCase: true, out var newStatus))
                return BadRequest($"Invalid status '{dto.Status}'. Valid values: Applied, Rejected.");

            if (newStatus != ScenarioStatus.Applied && newStatus != ScenarioStatus.Rejected)
                return BadRequest("Only 'Applied' or 'Rejected' status transitions are allowed here.");

            if (scenario.Status != ScenarioStatus.Applied && newStatus == ScenarioStatus.Applied)
            {
                var transactions = new List<Transaction>();
                string createdBy = User.Identity?.Name ?? "Scenario Application";

                foreach (var ev in scenario.Events.Where(e => e.IsActive))
                {
                    if (ev.OneTimeAmount.HasValue && ev.OneTimeAmount.Value != 0)
                    {
                        var amt = ev.OneTimeAmount.Value;
                        transactions.Add(new Transaction
                        {
                            CompanyId = scenario.CompanyId,
                            Date = ev.StartDate.ToDateTime(TimeOnly.MinValue),
                            Amount = Math.Abs(amt),
                            Type = amt > 0 ? TransactionType.Revenue : TransactionType.Expense,
                            Category = "Scenario Applied",
                            Description = $"[Scenario: {scenario.Name}] {ev.Label}",
                            CreatedBy = createdBy,
                            CreatedAt = DateTime.UtcNow
                        });
                    }

                    if (ev.RecurringAmount.HasValue && ev.RecurringAmount.Value != 0)
                    {
                        var currentAmt = ev.RecurringAmount.Value;
                        var limitDate = ev.EndDate ?? ev.StartDate.AddDays(scenario.HorizonDays);
                        var currentDate = ev.StartDate;
                        int monthCount = 0;

                        while (currentDate <= limitDate)
                        {
                            var amtThisMonth = currentAmt;
                            if (ev.RecurringGrowthPct.HasValue && ev.RecurringGrowthPct.Value != 0 && monthCount > 0)
                            {
                                amtThisMonth = currentAmt * (1 + (ev.RecurringGrowthPct.Value / 100m));
                                currentAmt = amtThisMonth;
                            }

                            transactions.Add(new Transaction
                            {
                                CompanyId = scenario.CompanyId,
                                Date = currentDate.ToDateTime(TimeOnly.MinValue),
                                Amount = Math.Abs(amtThisMonth),
                                Type = amtThisMonth > 0 ? TransactionType.Revenue : TransactionType.Expense,
                                Category = "Scenario Applied",
                                Description = $"[Scenario: {scenario.Name}] {ev.Label}",
                                CreatedBy = createdBy,
                                CreatedAt = DateTime.UtcNow
                            });

                            currentDate = currentDate.AddMonths(1);
                            monthCount++;
                        }
                    }
                }

                if (transactions.Any())
                {
                    await _context.Transactions.AddRangeAsync(transactions);

                    var transactionDates = transactions.Select(t => t.Date.Date).Distinct().ToList();
                    var existingAggregates = await _context.DailyAggregatedTransactions
                        .Where(a => a.CompanyId == scenario.CompanyId && transactionDates.Contains(a.Date))
                        .ToListAsync();

                    var aggregateMap = existingAggregates.ToDictionary(a => a.Date.Date);

                    foreach (var transaction in transactions)
                    {
                        var dateKey = transaction.Date.Date;
                        if (!aggregateMap.TryGetValue(dateKey, out var aggregate))
                        {
                            aggregate = new DailyAggregatedTransaction
                            {
                                CompanyId = scenario.CompanyId,
                                Date = dateKey,
                                TotalRevenue = 0,
                                TotalExpense = 0,
                                NetCashFlow = 0
                            };
                            await _context.DailyAggregatedTransactions.AddAsync(aggregate);
                            aggregateMap[dateKey] = aggregate;
                        }

                        if (transaction.Type == TransactionType.Revenue)
                            aggregate.TotalRevenue += transaction.Amount;
                        else
                            aggregate.TotalExpense += transaction.Amount;

                        aggregate.NetCashFlow += (transaction.Type == TransactionType.Revenue ? transaction.Amount : -transaction.Amount);
                    }

                    // Enqueue background job to recalculate forecasting
                    _backgroundJobs.Enqueue<ForecastingJob>(job => job.ExecuteAsync(scenario.CompanyId));
                }
            }

            scenario.Status = newStatus;
            scenario.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
            return Ok(MapToDto(scenario));
        }

        // ─── Mapping helpers ───────────────────────────────────────────────────────

        private static object MapToDto(Scenario s) => new
        {
            s.Id,
            s.Name,
            ScenarioType = s.ScenarioType.ToString(),
            Status = s.Status.ToString(),
            s.HorizonDays,
            s.CreatedAt,
            s.UpdatedAt,
            Events = s.Events?.Select(MapEventToDto) ?? Enumerable.Empty<object>()
        };

        private static object MapEventToDto(ScenarioEvent e) => new
        {
            e.Id,
            e.ScenarioId,
            EventType = e.EventType.ToString(),
            e.Label,
            StartDate = e.StartDate.ToString("yyyy-MM-dd"),
            EndDate = e.EndDate?.ToString("yyyy-MM-dd"),
            // e.OneTimeAmount,
            // e.RecurringAmount,
            // e.RecurringGrowthPct,
            e.IsActive,
            e.GroupKey,
            e.CreatedAt
        };
    }

    // ─── DTOs ──────────────────────────────────────────────────────────────────────

    public class CreateScenarioDto
    {
        public string Name { get; set; } = string.Empty;
        public ScenarioType ScenarioType { get; set; }
        public int? HorizonDays { get; set; }
    }

    public class CreateScenarioEventDto
    {
        public ScenarioEventType EventType { get; set; }
        public string Label { get; set; } = string.Empty;
        public DateOnly StartDate { get; set; }
        public DateOnly? EndDate { get; set; }
        public decimal? OneTimeAmount { get; set; }
        public decimal? RecurringAmount { get; set; }
        public decimal? RecurringGrowthPct { get; set; }
        public string? GroupKey { get; set; }
        public bool? IsActive { get; set; }
    }

    public class PatchScenarioEventDto
    {
        public ScenarioEventType? EventType { get; set; }
        public string? Label { get; set; }
        public DateOnly? StartDate { get; set; }
        public DateOnly? EndDate { get; set; }
        public decimal? OneTimeAmount { get; set; }
        public decimal? RecurringAmount { get; set; }
        public decimal? RecurringGrowthPct { get; set; }
        public bool? IsActive { get; set; }
        public string? GroupKey { get; set; }
    }

    public class CompareInvestorsDto
    {
        public int[] InvestorEventIds { get; set; } = Array.Empty<int>();
    }

    public class UpdateStatusDto
    {
        public string Status { get; set; } = string.Empty;
    }
}
