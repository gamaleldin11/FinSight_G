using BackEnd.Context;
using BackEnd.Models;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

namespace BackEnd.Services
{
    public class DatabaseSeeder
    {
        private readonly FinSightContext _context;
        private readonly IAggregationHelper _aggregationHelper;
        public DatabaseSeeder(FinSightContext context, IAggregationHelper aggregationHelper)
        {
            _context = context;
            _aggregationHelper = aggregationHelper;
        }

        public async Task SeedAsync()
        {
            // Migrations are already applied by Program.cs immediately before this runs, so we
            // deliberately do NOT call MigrateAsync() again here — it was a redundant round-trip
            // on every startup (doubly costly against a remote DB).

            // Check if company 789 exists, if not create it
            if (!await _context.Companies.AnyAsync(c => c.CompanyId == 789))
            {
                await _context.Database.ExecuteSqlRawAsync(
                    "SET IDENTITY_INSERT Companies ON; " +
                    "INSERT INTO Companies (CompanyId, Name, Industry, EmployeeCount, Description, CashBalance, CashThreshold, CreatedBy, CreatedAt, IsDeleted) " +
                    "VALUES (789, 'LangFlow Target Corp', 'Retail', 100, 'Agent Test Company', 244830.23, 30000.00, 'System', GETUTCDATE(), 0); " +
                    "SET IDENTITY_INSERT Companies OFF;"
                );
            }

            // Track whether the transaction table was re-seeded this run. If it was, every
            // company's aggregates must be rebuilt below; otherwise they'd be left stale.
            bool transactionsReseeded = false;

            // Always ensure the transactions are seeded from the daily aggregated csv to make the chart smooth
            var count789 = await _context.Transactions.CountAsync(t => t.CompanyId == 789);
            if (count789 < 7000)
            {
                string datasetPath = @"E:\Grad\datasets\updated datasets\daily_totals_shifted (1).csv";
                if (File.Exists(datasetPath))
                {
                    // Clear existing transactions for ALL companies so they are all clean and smooth.
                    // Only truncate when the source CSV is present, otherwise a missing CSV would
                    // wipe data seeded from a SQL dump (seed_data.sql) and leave the table empty.
                    await _context.Database.ExecuteSqlRawAsync("TRUNCATE TABLE Transactions;");

                    var lines = await File.ReadAllLinesAsync(datasetPath);
                    var dataLines = lines.Skip(1).Where(l => !string.IsNullOrWhiteSpace(l)).ToList();

                    // Re-fetch all companies
                    var allCompanies = await _context.Companies.ToListAsync();

                    var toInject = new List<Transaction>();
                    var random = new Random();

                    foreach (var company in allCompanies)
                    {
                        foreach (var line in dataLines)
                        {
                            var values = line.Split(',');
                            var date = DateTime.Parse(values[0]);
                            var expenses = decimal.Parse(values[1]);
                            var revenue = decimal.Parse(values[2]);

                            // Add Revenue transaction
                            if (revenue > 0)
                            {
                                var variation = company.CompanyId == 789 ? 1.0m : (decimal)(0.85 + random.NextDouble() * 0.3);
                                toInject.Add(new Transaction
                                {
                                    CompanyId = company.CompanyId,
                                    Date = date,
                                    Amount = Math.Round(revenue * variation, 2),
                                    Type = TransactionType.Revenue,
                                    Category = "Revenue",
                                    Description = "Daily Aggregated Revenue",
                                    VendorCustomer = "Customers",
                                    Balance = 0m,
                                    CostBehavior = CostBehavior.Fixed,
                                    CreatedAt = DateTime.UtcNow,
                                    IsDeleted = false,
                                    CreatedBy = "System"
                                });
                            }

                            // Add Expense transaction
                            if (expenses != 0)
                            {
                                var variation = company.CompanyId == 789 ? 1.0m : (decimal)(0.85 + random.NextDouble() * 0.3);
                                toInject.Add(new Transaction
                                {
                                    CompanyId = company.CompanyId,
                                    Date = date,
                                    Amount = Math.Round(Math.Abs(expenses) * variation, 2),
                                    Type = TransactionType.Expense,
                                    Category = "Expense",
                                    Description = "Daily Aggregated Expense",
                                    VendorCustomer = "Vendors",
                                    Balance = 0m,
                                    CostBehavior = CostBehavior.Variable,
                                    CreatedAt = DateTime.UtcNow,
                                    IsDeleted = false,
                                    CreatedBy = "System"
                                });
                            }
                        }
                    }

                    // Bulk insert in batches of 5000
                    int batchSize = 5000;
                    for (int i = 0; i < toInject.Count; i += batchSize)
                    {
                        var batch = toInject.Skip(i).Take(batchSize).ToList();
                        _context.Transactions.AddRange(batch);
                        await _context.SaveChangesAsync();
                    }

                    transactionsReseeded = true;
                }
            }

            // Ensure every company has its own daily aggregates. Backfills companies that
            // existed before the multi-tenant migration and keeps aggregates in sync with the
            // (re)seeded transactions. Runs at startup (no HTTP tenant) so filters are bypassed.
            var companyIds = await _context.Companies
                .Where(c => !c.IsDeleted)
                .Select(c => c.CompanyId)
                .ToListAsync();
            foreach (var cid in companyIds)
            {
                // Skip the expensive rebuild when aggregates already exist and transactions
                // weren't re-seeded this boot. Uploads keep aggregates current incrementally, so
                // a startup rebuild is only needed to backfill (first run / new company) or after
                // the transaction table was re-seeded above. This turns a per-boot
                // O(companies × rows) DB churn into a one-time cost.
                if (!transactionsReseeded)
                {
                    var hasAggregates = await _context.DailyAggregatedTransactions
                        .IgnoreQueryFilters()
                        .AnyAsync(a => a.CompanyId == cid);
                    if (hasAggregates) continue;
                }

                var hasTransactions = await _context.Transactions
                    .IgnoreQueryFilters()
                    .AnyAsync(t => t.CompanyId == cid && !t.IsDeleted);
                if (hasTransactions)
                    await _aggregationHelper.RebuildAggregatesForCompanyAsync(cid);
            }

            // Seed Forecast
            if (!await _context.Forecasts.AnyAsync(f => f.CompanyId == 789))
            {
                var forecast = new Forecast
                {
                    CompanyId = 789,
                    ForecastDate = DateTime.UtcNow,
                    Cash30Days = 18500m,
                    Cash60Days = 12000m,
                    Cash90Days = 8500m,
                    RiskLevel = RiskLevel.High,
                    AIExplanation = "Simulated forecast generated by DatabaseSeeder.",
                    CreatedAt = DateTime.UtcNow
                };

                _context.Forecasts.Add(forecast);
                await _context.SaveChangesAsync();
            }
        }
    }
}
