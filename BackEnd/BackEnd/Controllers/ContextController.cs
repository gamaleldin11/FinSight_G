using System;
using System.Linq;
using System.Threading.Tasks;
using BackEnd.Context;
using BackEnd.Infrastructure.Security;
using BackEnd.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BackEnd.Controllers
{
    /// <summary>
    /// Provides dedicated endpoints for LangFlow Agentic RAG flows to securely query company context.
    /// Authenticated by the shared webhook secret (agent calls, no JWT).
    /// </summary>
    [ApiController]
    [Route("api/context")]
    [WebhookSecret]
    public class ContextController : ControllerBase
    {
        private readonly FinSightContext _context;

        public ContextController(FinSightContext context)
        {
            _context = context;
        }

        [HttpGet("company/{companyId}/summary")]
        public async Task<IActionResult> GetCompanySummary(int companyId)
        {
            var company = await _context.Companies
                .FirstOrDefaultAsync(c => c.CompanyId == companyId && !c.IsDeleted);

            if (company == null) return NotFound();

            return Ok(new
            {
                company.Name,
                company.Industry,
                company.CashBalance,
                company.CashThreshold
            });
        }

        [HttpGet("company/{companyId}/expenses/top")]
        public async Task<IActionResult> GetTopExpenses(int companyId, [FromQuery] int days = 30, [FromQuery] int count = 5)
        {
            var cutoffDate = DateTime.Today.AddDays(-days);

            var expenses = await _context.Transactions
                .Where(t => t.CompanyId == companyId && t.Type == TransactionType.Expense && t.Date >= cutoffDate && !t.IsDeleted)
                .GroupBy(t => new { t.Category, t.VendorCustomer })
                .Select(g => new
                {
                    Category = g.Key.Category,
                    Vendor = g.Key.VendorCustomer,
                    TotalAmount = g.Sum(t => t.Amount)
                })
                .OrderByDescending(x => x.TotalAmount)
                .Take(count)
                .ToListAsync();

            return Ok(expenses);
        }

        [HttpGet("company/{companyId}/forecasts/latest")]
        public async Task<IActionResult> GetLatestForecast(int companyId)
        {
            var forecast = await _context.Forecasts
                .Where(f => f.CompanyId == companyId && !f.IsDeleted)
                .OrderByDescending(f => f.ForecastDate)
                .FirstOrDefaultAsync();

            if (forecast == null) return NotFound();

            return Ok(new
            {
                forecast.ForecastId,
                forecast.ForecastDate,
                forecast.Cash30Days,
                forecast.Cash60Days,
                forecast.Cash90Days,
                forecast.RiskLevel,
                forecast.AIExplanation
            });
        }
    }
}
