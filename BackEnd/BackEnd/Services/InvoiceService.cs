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
using Hangfire;

namespace BackEnd.Services
{
    public class InvoiceService : IInvoiceService
    {
        private readonly FinSightContext _context;
        private readonly ICsvParserService<InvoiceCsvRecord> _csvParser;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ITransactionCategorizer _categorizer;
        private readonly IBackgroundJobClient _backgroundJobs;

        public InvoiceService(
            FinSightContext context,
            ICsvParserService<InvoiceCsvRecord> csvParser,
            IUnitOfWork unitOfWork,
            ITransactionCategorizer categorizer,
            IBackgroundJobClient backgroundJobs)
        {
            _context = context;
            _csvParser = csvParser;
            _unitOfWork = unitOfWork;
            _categorizer = categorizer;
            _backgroundJobs = backgroundJobs;
        }

        public async Task<int> UploadInvoicesAsync(UploadInvoicesCommand command, string username)
        {
            if (command.File == null || command.File.Length == 0)
            {
                throw new ArgumentException("Uploaded file is null or empty.");
            }

            var company = await _context.Companies
                .FirstOrDefaultAsync(c => c.CompanyId == command.CompanyId && !c.IsDeleted);
            var simulatedToday = company?.SimulatedToday ?? DateTime.Today;

            using var stream = command.File.OpenReadStream();
            var csvRecords = _csvParser.ParseCsv(stream);

            var invoices = new List<InvoiceBill>();
            var newTransactions = new List<Transaction>();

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
                DateTime? paymentDate = null;

                if (record.Status.Equals("Paid", StringComparison.OrdinalIgnoreCase))
                {
                    invoiceStatus = InvoiceStatus.Paid;
                    paymentDate = simulatedToday;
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
                    PaymentDate = paymentDate,
                    CreatedBy = username,
                    CreatedAt = DateTime.UtcNow,
                    IsDeleted = false
                };

                invoices.Add(invoice);

                if (invoiceStatus == InvoiceStatus.Paid)
                {
                    var transactionType = invoiceType == InvoiceType.Receivable ? TransactionType.Revenue : TransactionType.Expense;
                    var description = $"Payment for Invoice {invoice.InvoiceNumber}";
                    var (category, costBehavior) = _categorizer.Categorize(transactionType, description, invoice.VendorCustomer, invoice.Amount);

                    var transaction = new Transaction
                    {
                        CompanyId = command.CompanyId,
                        Date = simulatedToday,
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
                    newTransactions.Add(transaction);
                }
            }

            if (invoices.Count > 0)
            {
                await _context.InvoiceBills.AddRangeAsync(invoices);
            }

            if (newTransactions.Count > 0)
            {
                await _context.Transactions.AddRangeAsync(newTransactions);

                // Upsert DailyAggregatedTransactions based on new payment transactions
                var transactionDates = newTransactions.Select(t => t.Date.Date).Distinct().ToList();
                var existingAggregates = await _context.DailyAggregatedTransactions
                    .Where(a => transactionDates.Contains(a.Date))
                    .ToListAsync();

                var aggregateMap = existingAggregates.ToDictionary(a => a.Date.Date);

                foreach (var transaction in newTransactions)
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
            }

            if (invoices.Count > 0 || newTransactions.Count > 0)
            {
                await _context.SaveChangesAsync();
            }

            return invoices.Count;
        }

        /// <summary>
        /// [Jira Task: KAN-162]
        /// Retrieves invoices and bills associated with a given company ID using server-side paging.
        /// </summary>
        /// <param name="companyId">The unique identifier of the company.</param>
        /// <param name="pageNumber">The current page number (1-based).</param>
        /// <param name="pageSize">The maximum number of records per page.</param>
        /// <returns>A paginated response containing InvoiceBillDTO records.</returns>
        public async Task<PaginatedResponse<InvoiceBillDTO>> GetInvoicesByCompanyAsync(int companyId, int pageNumber, int pageSize, string? status)
        {
            if (pageNumber < 1) pageNumber = 1;
            if (pageSize < 1) pageSize = 1;
            pageSize = Math.Min(pageSize, 100);

            var company = await _context.Companies
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.CompanyId == companyId);

            var simulatedToday = company?.SimulatedToday ?? DateTime.Today;

            var query = _context.InvoiceBills
                .AsNoTracking()
                .Where(ib => ib.CompanyId == companyId && !ib.IsDeleted);

            if (!string.IsNullOrWhiteSpace(status))
            {
                if (Enum.TryParse<InvoiceStatus>(status, true, out var statusEnum))
                {
                    // Single source of truth for "is this row actually overdue right now"
                    bool IsOverdueExpr(InvoiceBill ib) =>
                        ib.Status != InvoiceStatus.Paid && ib.DueDate.Date < simulatedToday.Date;

                    if (statusEnum == InvoiceStatus.Overdue)
                    {
                        query = query.Where(ib =>
                            ib.Status == InvoiceStatus.Overdue ||
                            (ib.Status != InvoiceStatus.Paid && ib.DueDate.Date < simulatedToday.Date));
                    }
                    else if (statusEnum == InvoiceStatus.Pending)
                    {
                        // Pending means stored-as-Pending AND not actually past due
                        query = query.Where(ib =>
                            ib.Status == InvoiceStatus.Pending &&
                            ib.DueDate.Date >= simulatedToday.Date);
                    }
                    else
                    {
                        // Paid (and any other literal statuses) — flat equality is fine
                        query = query.Where(ib => ib.Status == statusEnum);
                    }
                }
            }

            query = query.OrderBy(ib => ib.DueDate);

            var totalRecords = await query.CountAsync();
            var totalPages = totalRecords == 0 ? 0 : (int)Math.Ceiling(totalRecords / (double)pageSize);

            var invoices = await query
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var dtos = new List<InvoiceBillDTO>();
            foreach (var ib in invoices)
            {
                var state = ib.Status;
                if (state != InvoiceStatus.Paid && ib.DueDate.Date < simulatedToday.Date)
                {
                    state = InvoiceStatus.Overdue;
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
                    Status = state.ToString(),
                    PaymentDate = ib.PaymentDate,
                    DaysLeft = (ib.DueDate.Date - simulatedToday.Date).Days
                });
            }

            return new PaginatedResponse<InvoiceBillDTO>
            {
                TotalRecords = totalRecords,
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalPages = totalPages,
                Data = dtos
            };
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

                // Upsert DailyAggregatedTransactions
                var targetDate = paymentDate.Date;
                var aggregate = await _context.DailyAggregatedTransactions
                    .FirstOrDefaultAsync(d => d.Date == targetDate);

                if (aggregate == null)
                {
                    aggregate = new DailyAggregatedTransaction
                    {
                        CompanyId = companyId,
                        Date = targetDate,
                        TotalRevenue = transactionType == TransactionType.Revenue ? invoice.Amount : 0,
                        TotalExpense = transactionType == TransactionType.Expense ? -invoice.Amount : 0,
                        NetCashFlow = transactionType == TransactionType.Revenue ? invoice.Amount : -invoice.Amount
                    };
                    await _context.DailyAggregatedTransactions.AddAsync(aggregate);
                }
                else
                {
                    if (transactionType == TransactionType.Revenue)
                    {
                        aggregate.TotalRevenue += invoice.Amount;
                        aggregate.NetCashFlow += invoice.Amount;
                    }
                    else
                    {
                        aggregate.TotalExpense -= invoice.Amount;
                        aggregate.NetCashFlow -= invoice.Amount;
                    }
                }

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

            // 6. Regenerate the forecast in the background so the dashboard chart updates (via the
            // SignalR ReceiveForecastUpdate push in ForecastingJob) without blocking this response
            // on Nixtla/LangFlow — same pattern as CSV uploads.
            _backgroundJobs.Enqueue<ForecastingJob>(j => j.ExecuteAsync(companyId));

            return resultDto!;
        }
    }
}
