using BackEnd.Context;
using BackEnd.Models;
using Microsoft.EntityFrameworkCore;

namespace BackEnd.Services
{
    public interface IAggregationHelper
    {
        /// <summary>
        /// Rebuilds the <see cref="DailyAggregatedTransaction"/> rows for a single company from its
        /// live (non-deleted) transactions. Used at registration (after template data is seeded),
        /// and by the one-time backfill. Bypasses the tenant query filter so it works from any
        /// context (an authenticated request, a background job, or startup).
        /// </summary>
        Task RebuildAggregatesForCompanyAsync(int companyId);
    }

    public class AggregationHelper : IAggregationHelper
    {
        private readonly FinSightContext _context;

        public AggregationHelper(FinSightContext context)
        {
            _context = context;
        }

        public async Task RebuildAggregatesForCompanyAsync(int companyId)
        {
            // Clear any existing aggregates for this company (deterministic rebuild).
            var existing = await _context.DailyAggregatedTransactions
                .IgnoreQueryFilters()
                .Where(a => a.CompanyId == companyId)
                .ToListAsync();
            if (existing.Count > 0)
                _context.DailyAggregatedTransactions.RemoveRange(existing);

            // Recompute per-day totals from the company's own transactions.
            var perDay = await _context.Transactions
                .IgnoreQueryFilters()
                .Where(t => t.CompanyId == companyId && !t.IsDeleted)
                .GroupBy(t => t.Date.Date)
                .Select(g => new
                {
                    Date = g.Key,
                    Revenue = g.Where(t => t.Type == TransactionType.Revenue).Sum(t => t.Amount),
                    Expense = g.Where(t => t.Type == TransactionType.Expense).Sum(t => t.Amount)
                })
                .ToListAsync();

            var aggregates = perDay.Select(d => new DailyAggregatedTransaction
            {
                CompanyId = companyId,
                Date = d.Date,
                TotalRevenue = d.Revenue,
                // Keep the established sign convention (expenses stored negative, matching
                // TransactionService.UploadTransactionsAsync and ForecastingJob).
                TotalExpense = -d.Expense,
                NetCashFlow = d.Revenue - d.Expense
            }).ToList();

            await _context.DailyAggregatedTransactions.AddRangeAsync(aggregates);
            await _context.SaveChangesAsync();
        }
    }
}
