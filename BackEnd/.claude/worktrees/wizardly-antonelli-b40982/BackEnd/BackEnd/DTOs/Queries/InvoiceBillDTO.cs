using System;

namespace BackEnd.DTOs.Queries
{
    /// <summary>
    /// Data Transfer Object representing an Invoice or Bill projection for query responses.
    /// Helps avoid circular references and keeps the frontend data models clean.
    /// </summary>
    public class InvoiceBillDTO
    {
        public int InvoiceBillId { get; set; }
        public string InvoiceNumber { get; set; } = string.Empty;
        public string VendorCustomer { get; set; } = string.Empty;
        public DateTime IssueDate { get; set; }
        public DateTime DueDate { get; set; }
        public decimal Amount { get; set; }
        public string Type { get; set; } = string.Empty; // "Receivable" (AR) or "Payable" (AP)
        public string Status { get; set; } = string.Empty; // "Pending", "Paid", "Overdue"
        public DateTime? PaymentDate { get; set; }
        public int DaysLeft { get; set; }
    }
}
