using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BackEnd.Context;
using BackEnd.DTOs.Queries;
using BackEnd.Models;
using Microsoft.EntityFrameworkCore;

namespace BackEnd.Services
{
    /// <summary>
    /// Implementation of Cash Flow Aggregation.
    /// Gathers historical net cash flows from transactions and expected future flows from open AR/AP.
    /// </summary>
    public class CashFlowAggregationService : ICashFlowAggregationService
    {
        private readonly FinSightContext _context;

        public CashFlowAggregationService(FinSightContext context)
        {
            _context = context;
        }

        public async Task<ForecastRequest> AggregateCashFlowAsync(GetForecastInputQuery query)
        {
            var company = await _context.Companies
                .FirstOrDefaultAsync(c => c.CompanyId == query.CompanyId && !c.IsDeleted);

            if (company == null)
                throw new ArgumentException("Company not found.");

            // 1. Get Historical Transactions within the timeframe
            var transactions = await _context.Transactions
                .Where(t => t.CompanyId == query.CompanyId && !t.IsDeleted && t.Date >= query.HistoricalStartDate && t.Date <= query.EndDate)
                .ToListAsync();

            // 2. Group historical net flows by Date
            var dailyHistoricalFlows = transactions
                .GroupBy(t => t.Date.Date)
                .Select(g => new
                {
                    Date = g.Key,
                    NetFlow = g.Sum(t => t.Type == TransactionType.Revenue ? t.Amount : -t.Amount)
                })
                .ToDictionary(k => k.Date, v => v.NetFlow);

            // 3. Merge Expected Cash Flows from Pending Invoices
            var openInvoices = await _context.InvoiceBills
                .Where(i => i.CompanyId == query.CompanyId && !i.IsDeleted && i.Status == InvoiceStatus.Pending)
                .ToListAsync();

            foreach (var invoice in openInvoices)
            {
                var date = invoice.DueDate.Date;
                // Only merge if it falls in our reconstruction window
                if (date >= query.HistoricalStartDate && date <= query.EndDate)
                {
                    var flow = invoice.Type == InvoiceType.Receivable ? invoice.Amount : -invoice.Amount;
                    if (dailyHistoricalFlows.ContainsKey(date))
                        dailyHistoricalFlows[date] += flow;
                    else
                        dailyHistoricalFlows[date] = flow;
                }
            }

            // 4. Reconstruct balances
            var dates = new List<DateTime>();
            var values = new List<decimal>();

            var totalDays = (query.EndDate - query.HistoricalStartDate).Days;
            
            var currentBalance = company.CashBalance;

            // Reconstruct backwards from EndDate to HistoricalStartDate
            for (int i = 0; i <= totalDays; i++)
            {
                var targetDate = query.EndDate.AddDays(-i).Date;
                
                dates.Add(targetDate);
                values.Add(currentBalance);

                var historicalFlow = dailyHistoricalFlows.ContainsKey(targetDate) ? dailyHistoricalFlows[targetDate] : 0;
                
                currentBalance -= historicalFlow;
            }

            // Reverse to be chronological
            dates.Reverse();
            values.Reverse();

            // To support merging expected cash flow, we can append them to the request if TimeGPT expects a continuous timeline
            // But TimeGPT expects historical points. 
            // We will just compile the data into the request object. 

            return new ForecastRequest
            {
                Values = values,
                Timestamps = dates,
                Horizon = query.HorizonDays,
                Frequency = query.Frequency
            };
        }
    }
}
