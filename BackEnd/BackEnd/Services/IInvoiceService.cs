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
        /// Retrieves invoices and bills for a given company using server-side paging.
        /// </summary>
        /// <param name="companyId">The unique identifier of the company.</param>
        /// <param name="pageNumber">The current page number (1-based).</param>
        /// <param name="pageSize">The maximum number of records per page.</param>
        /// <param name="status">Optional invoice status filter: Pending, Overdue, or Paid.</param>
        /// <returns>A paginated response containing InvoiceBillDTO records.</returns>
        Task<PaginatedResponse<InvoiceBillDTO>> GetInvoicesByCompanyAsync(int companyId, int pageNumber, int pageSize, string? status);

        /// <summary>
        /// Marks a pending or overdue invoice/bill as paid, creates a transaction, and triggers forecast updates.
        /// </summary>
        Task<InvoiceBillDTO> MarkAsPaidAsync(int invoiceId, int companyId, string username);
    }
}

