using BackEnd.Context;
using BackEnd.DTOs.Commands;
using BackEnd.Models;
using Microsoft.EntityFrameworkCore;

namespace BackEnd.Services
{
    public class TransactionService : ITransactionService
    {
        private readonly FinSightContext _context;
        private readonly ITransactionCsvParser _csvParser;

        public TransactionService(
            FinSightContext context,
            ITransactionCsvParser csvParser)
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
            var csvRecords = _csvParser.ParseTransactionsCsv(stream);

            var transactions = new List<Transaction>();

            foreach (var record in csvRecords)
            {
                var transaction = new Transaction
                {
                    CompanyId = command.CompanyId,
                    Date = record.Date,
                    Amount = record.Amount,
                    Type = record.Type,
                    Category = record.Category,
                    Description = record.Description,
                    VendorCustomer = record.VendorCustomer,
                    Balance = record.Balance,
                    CreatedBy = username,
                    CreatedAt = DateTime.UtcNow
                };

                transactions.Add(transaction);
            }

            if (transactions.Count > 0)
            {
                await _context.Transactions.AddRangeAsync(transactions);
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

            // If these fields exist in your Transaction model, keep them.
            // Otherwise remove them.
            // transaction.UpdatedBy = userName;
            // transaction.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeleteTransactionAsync(int id, string userName)
        {
            var transaction = await _context.Transactions
                .FirstOrDefaultAsync(t => t.TransactionId == id && !t.IsDeleted);

            if (transaction == null)
                return false;

            // Soft delete
            transaction.IsDeleted = true;

            // If these fields exist in your Transaction model, keep them.
            // Otherwise remove them.
            // transaction.UpdatedBy = userName;
            // transaction.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return true;
        }
    }
}
