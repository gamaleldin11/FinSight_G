using BackEnd.Context;
using BackEnd.DTOs.Commands;
using BackEnd.Models;
using Microsoft.EntityFrameworkCore;

namespace BackEnd.Services
{
    public class TransactionService : ITransactionService
    {
        private readonly FinSightContext _context;
        private readonly ICsvParserService<BankStatementRecord> _csvParser;

        public TransactionService(
            FinSightContext context,
            ICsvParserService<BankStatementRecord> csvParser)
        {
            _context = context;
            _csvParser = csvParser;
        }

        public async Task<int> UploadTransactionsAsync(
            UploadTransactionsCommand command,
            string username)
        {
            if (command.File == null || command.File.Length == 0)
                throw new ArgumentException("Uploaded file is null or empty.");

            using var stream = command.File.OpenReadStream();
            var csvRecords = _csvParser.ParseCsv(stream);

            var transactions = csvRecords.Select(record => new Transaction
            {
                CompanyId = command.CompanyId,
                Date = record.Date,
                Amount = record.Amount,
                Type = record.Type,
                Category = record.Category,
                Description = record.Description,
                //VendorCustomer = record.VendorCustomer,
                //Balance = record.Balance,
                CreatedBy = username,
                CreatedAt = DateTime.UtcNow
            }).ToList();

            if (transactions.Count > 0)
            {
                await _context.Transactions.AddRangeAsync(transactions);

                // Upsert DailyAggregatedTransactions based on uploaded transactions
                var transactionDates = transactions.Select(t => t.Date.Date).Distinct().ToList();
                var existingAggregates = await _context.DailyAggregatedTransactions
                    .Where(a => transactionDates.Contains(a.Date))
                    .ToListAsync();

                var aggregateMap = existingAggregates.ToDictionary(a => a.Date.Date);

                foreach (var transaction in transactions)
                {
                    var dateKey = transaction.Date.Date;
                    if (!aggregateMap.TryGetValue(dateKey, out var aggregate))
                    {
                        aggregate = new DailyAggregatedTransaction
                        {
                            CompanyId = command.CompanyId,
                            Date = dateKey,
                            TotalRevenue = 0,
                            TotalExpense = 0,
                            NetCashFlow = 0
                        };
                        await _context.DailyAggregatedTransactions.AddAsync(aggregate);
                        aggregateMap[dateKey] = aggregate;
                    }

                    if (transaction.Type == TransactionType.Revenue)
                    {
                        aggregate.TotalRevenue += transaction.Amount;
                        aggregate.NetCashFlow += transaction.Amount;
                    }
                    else if (transaction.Type == TransactionType.Expense)
                    {
                        aggregate.TotalExpense -= transaction.Amount;
                        aggregate.NetCashFlow -= transaction.Amount;
                    }
                }

                await _context.SaveChangesAsync();
            }

            return transactions.Count;
        }

        public async Task<List<Transaction>> GetTransactionsByCompanyAsync(int companyId)
        {
            return await _context.Transactions
                .Where(t => t.CompanyId == companyId && !t.IsDeleted)
                .OrderByDescending(t => t.Date)
                .ToListAsync();
        }

        public async Task<bool> UpdateTransactionAsync(int id, UpdateTransactionDto dto, string userName)
        {
            // Tenant-safe: the global CompanyId query filter scopes this lookup to the caller's
            // company, so a cross-tenant id simply resolves to null (no IDOR).
            var transaction = await _context.Transactions
                .FirstOrDefaultAsync(t => t.TransactionId == id && !t.IsDeleted);

            if (transaction == null)
                return false;

            transaction.Date = dto.Date;
            transaction.Amount = dto.Amount;
            transaction.Type = dto.Type;
            transaction.Category = dto.Category;
            transaction.Description = dto.Description;
            transaction.VendorCustomer = dto.VendorCustomer;
            transaction.Balance = dto.Balance;

            transaction.ModifiedBy = userName;
            transaction.ModifiedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeleteTransactionAsync(int id, string userName)
        {
            var transaction = await _context.Transactions
                .FirstOrDefaultAsync(t => t.TransactionId == id && !t.IsDeleted);

            if (transaction == null)
                return false;

            transaction.IsDeleted = true;

            transaction.DeletedBy = userName;
            transaction.DeletedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return true;
        }
    }
}