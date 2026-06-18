using BackEnd.Context;
using BackEnd.DTOs.Commands;
using BackEnd.Models;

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
    }
}
