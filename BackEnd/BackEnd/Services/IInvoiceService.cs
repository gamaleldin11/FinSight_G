using System.Collections.Generic;
using System.Threading.Tasks;
using BackEnd.DTOs.Commands;
using BackEnd.DTOs.Queries;

namespace BackEnd.Services
{
    public interface IInvoiceService
    {
        Task<int> UploadInvoicesAsync(UploadInvoicesCommand command, string username);

        /// <summary>
        /// [Jira Task: KAN-162]
        /// Retrieves all invoices and bills associated with a given company ID.
        /// Projects them to DTOs for client consumption.
        /// </summary>
        /// <param name="companyId">The unique identifier of the company.</param>
        /// <returns>A list of InvoiceBillDTO records.</returns>
        Task<List<InvoiceBillDTO>> GetInvoicesByCompanyAsync(int companyId);

        /// <summary>
        /// Marks a pending or overdue invoice/bill as paid, creates a transaction, and triggers forecast updates.
        /// </summary>
        Task<InvoiceBillDTO> MarkAsPaidAsync(int invoiceId, int companyId, string username);
    }
}

