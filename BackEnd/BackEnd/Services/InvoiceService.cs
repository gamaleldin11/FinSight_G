using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using BackEnd.Context;
using BackEnd.DTOs.Commands;
using BackEnd.DTOs.Queries;
using BackEnd.Models;
using BackEnd.Repositories;
using Microsoft.EntityFrameworkCore;

namespace BackEnd.Services
{
    public class InvoiceService : IInvoiceService
    {
        private readonly FinSightContext _context;
        private readonly ICsvParserService<InvoiceCsvRecord> _csvParser;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ITransactionCategorizer _categorizer;
        private readonly ForecastingJob _forecastingJob;

        public InvoiceService(
            FinSightContext context, 
            ICsvParserService<InvoiceCsvRecord> csvParser,
            IUnitOfWork unitOfWork,
            ITransactionCategorizer categorizer,
            ForecastingJob forecastingJob)
        {
            _context = context;
            _csvParser = csvParser;
            _unitOfWork = unitOfWork;
            _categorizer = categorizer;
            _forecastingJob = forecastingJob;
        }

        public async Task<int> UploadInvoicesAsync(UploadInvoicesCommand command, string username)
        {
            if (command.File == null || command.File.Length == 0)
            {
                throw new ArgumentException("Uploaded file is null or empty.");
            }

            using var stream = command.File.OpenReadStream();
            var csvRecords = _csvParser.ParseCsv(stream);

            var invoices = new List<InvoiceBill>();

            foreach (var record in csvRecords)
            {
                // Parse Invoice Type
                var invoiceType = InvoiceType.Receivable;
                if (record.Type.Equals("AP", StringComparison.OrdinalIgnoreCase) ||
                    record.Type.Equals("Payable", StringComparison.OrdinalIgnoreCase) ||
                    record.Type.Equals("Expense", StringComparison.OrdinalIgnoreCase))
                {
                    invoiceType = InvoiceType.Payable;
                }

                // Parse Invoice Status
                var invoiceStatus = InvoiceStatus.Pending;
                if (record.Status.Equals("Paid", StringComparison.OrdinalIgnoreCase))
                {
                    invoiceStatus = InvoiceStatus.Paid;
                }
                else if (record.Status.Equals("Overdue", StringComparison.OrdinalIgnoreCase))
                {
                    invoiceStatus = InvoiceStatus.Overdue;
                }

                var invoice = new InvoiceBill
                {
                    CompanyId = command.CompanyId,
                    InvoiceNumber = record.InvoiceNumber,
                    VendorCustomer = record.VendorCustomer,
                    IssueDate = record.IssueDate,
                    DueDate = record.DueDate,
                    Amount = record.Amount,
                    Type = invoiceType,
                    Status = invoiceStatus,
                    CreatedBy = username,
                    CreatedAt = DateTime.UtcNow,
                    IsDeleted = false
                };

                invoices.Add(invoice);
            }

            if (invoices.Count > 0)
            {
                await _context.InvoiceBills.AddRangeAsync(invoices);
                await _context.SaveChangesAsync();
            }

            return invoices.Count;
        }

        /// <summary>
        /// [Jira Task: KAN-162]
        /// Retrieves all invoices and bills associated with a given company ID.
        /// Projects them to DTOs for client consumption.
        /// </summary>
        /// <param name="companyId">The unique identifier of the company.</param>
        /// <returns>A list of InvoiceBillDTO records.</returns>
        public async Task<List<InvoiceBillDTO>> GetInvoicesByCompanyAsync(int companyId)
        {
            var company = await _context.Companies
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.CompanyId == companyId);

            var simulatedToday = company?.SimulatedToday ?? DateTime.Today;

            var invoices = await _context.InvoiceBills
                .AsNoTracking()
                .Where(ib => ib.CompanyId == companyId && !ib.IsDeleted)
                .OrderBy(ib => ib.DueDate)
                .ToListAsync();

            var dtos = new List<InvoiceBillDTO>();
            foreach (var ib in invoices)
            {
                var status = ib.Status;
                if (status != InvoiceStatus.Paid && ib.DueDate.Date < simulatedToday.Date)
                {
                    status = InvoiceStatus.Overdue;
                }

                dtos.Add(new InvoiceBillDTO
                {
                    InvoiceBillId = ib.InvoiceBillId,
                    InvoiceNumber = ib.InvoiceNumber,
                    VendorCustomer = ib.VendorCustomer,
                    IssueDate = ib.IssueDate,
                    DueDate = ib.DueDate,
                    Amount = ib.Amount,
                    Type = ib.Type.ToString(),
                    Status = status.ToString(),
                    PaymentDate = ib.PaymentDate,
                    DaysLeft = (ib.DueDate.Date - simulatedToday.Date).Days
                });
            }
            return dtos;
        }

        public async Task<InvoiceBillDTO> MarkAsPaidAsync(int invoiceId, int companyId, string username)
        {
            InvoiceBillDTO? resultDto = null;

            await _unitOfWork.ExecuteTransactionAsync(async () =>
            {
                // 1. Fetch invoice
                var invoice = await _context.InvoiceBills
                    .FirstOrDefaultAsync(ib => ib.InvoiceBillId == invoiceId && ib.CompanyId == companyId && !ib.IsDeleted);

                if (invoice == null)
                {
                    throw new KeyNotFoundException("Invoice not found.");
                }

                if (invoice.Status == InvoiceStatus.Paid)
                {
                    throw new InvalidOperationException("Invoice is already paid.");
                }

                // 2. Fetch company to get simulated today date
                var company = await _context.Companies
                    .FirstOrDefaultAsync(c => c.CompanyId == companyId && !c.IsDeleted);

                if (company == null)
                {
                    throw new KeyNotFoundException("Company not found.");
                }

                var paymentDate = company.SimulatedToday ?? DateTime.Today;

                // 3. Update invoice status
                invoice.Status = InvoiceStatus.Paid;
                invoice.PaymentDate = paymentDate;
                invoice.ModifiedBy = username;
                invoice.ModifiedAt = DateTime.UtcNow;

                // 4. Create actual cash flow transaction
                var transactionType = invoice.Type == InvoiceType.Receivable ? TransactionType.Revenue : TransactionType.Expense;
                var description = $"Payment for Invoice {invoice.InvoiceNumber}";
                var (category, costBehavior) = _categorizer.Categorize(transactionType, description, invoice.VendorCustomer, invoice.Amount);

                var transaction = new Transaction
                {
                    CompanyId = companyId,
                    Date = paymentDate,
                    AccountNumber = "INV-" + invoice.InvoiceNumber,
                    Type = transactionType,
                    Amount = invoice.Amount,
                    Category = category,
                    Description = description,
                    VendorCustomer = invoice.VendorCustomer,
                    CreatedBy = username,
                    CreatedAt = DateTime.UtcNow,
                    CostBehavior = costBehavior,
                    IsDeleted = false
                };

                await _context.Transactions.AddAsync(transaction);

                // 5. Build output DTO inside the transaction block
                resultDto = new InvoiceBillDTO
                {
                    InvoiceBillId = invoice.InvoiceBillId,
                    InvoiceNumber = invoice.InvoiceNumber,
                    VendorCustomer = invoice.VendorCustomer,
                    IssueDate = invoice.IssueDate,
                    DueDate = invoice.DueDate,
                    Amount = invoice.Amount,
                    Type = invoice.Type.ToString(),
                    Status = "Paid",
                    PaymentDate = paymentDate,
                    DaysLeft = 0
                };
            });

            // 6. Recalculate forecast service (updates forecast history & predicts cash balance, triggering alerts & Langflow)
            await _forecastingJob.ExecuteAsync(companyId);

            return resultDto!;
        }
    }
}
