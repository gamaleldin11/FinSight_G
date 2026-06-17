using CsvHelper.Configuration;
using System;

namespace BackEnd.DTOs.Commands
{
    public sealed class InvoiceCsvMap : ClassMap<InvoiceCsvRecord>
    {
        public InvoiceCsvMap()
        {
            Map(m => m.InvoiceNumber).Name("invoicenumber", "invoice_number", "number", "id");
            Map(m => m.VendorCustomer).Name("vendorcustomer", "vendor_customer", "client", "customer", "vendor");
            Map(m => m.IssueDate).Name("issuedate", "issue_date", "date");
            Map(m => m.DueDate).Name("duedate", "due_date");
            Map(m => m.Amount).Name("amount", "value", "total");
            Map(m => m.Type).Name("type", "invoice_type", "ar_ap");
            Map(m => m.Status).Name("status", "invoice_status");
        }
    }

    public class InvoiceCsvRecord
    {
        public string InvoiceNumber { get; set; } = string.Empty;
        public string VendorCustomer { get; set; } = string.Empty;
        public DateTime IssueDate { get; set; }
        public DateTime DueDate { get; set; }
        public decimal Amount { get; set; }
        public string Type { get; set; } = string.Empty; // e.g., "AR", "AP", "Receivable", "Payable"
        public string Status { get; set; } = string.Empty; // e.g., "Pending", "Paid", "Overdue"
    }
}
