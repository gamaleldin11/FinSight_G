using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using BackEnd.Context;
using BackEnd.DTOs.Commands;
using BackEnd.DTOs.Queries;
using BackEnd.Models;
using Microsoft.EntityFrameworkCore;

namespace BackEnd.Services
{
    public class InvoiceService : IInvoiceService
    {
        private readonly FinSightContext _context;
        private readonly ICsvParserService<InvoiceCsvRecord> _csvParser;

        public InvoiceService(FinSightContext context, ICsvParserService<InvoiceCsvRecord> csvParser)
        {
            _context = context;
            _csvParser = csvParser;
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
            return await _context.InvoiceBills
                .AsNoTracking()
                .Where(ib => ib.CompanyId == companyId && !ib.IsDeleted)
                .OrderBy(ib => ib.DueDate)
                .Select(ib => new InvoiceBillDTO
                {
                    InvoiceBillId = ib.InvoiceBillId,
                    InvoiceNumber = ib.InvoiceNumber,
                    VendorCustomer = ib.VendorCustomer,
                    IssueDate = ib.IssueDate,
                    DueDate = ib.DueDate,
                    Amount = ib.Amount,
                    Type = ib.Type.ToString(),
                    Status = ib.Status.ToString()
                })
                .ToListAsync();
        }
    }
}
