using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BackEnd.Models
{
    public enum InvoiceType : byte
    {
        Receivable = 1, // AR (Revenue)
        Payable = 2     // AP (Expense)
    }

    public enum InvoiceStatus : byte
    {
        Pending = 1,
        Paid = 2,
        Overdue = 3
    }

    public class InvoiceBill
    {
        public int InvoiceBillId { get; set; }

        [ForeignKey("Company")]
        public int? CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        [Required]
        [MaxLength(100)]
        public string InvoiceNumber { get; set; } = string.Empty;

        [Required]
        [MaxLength(200)]
        public string VendorCustomer { get; set; } = string.Empty;

        public DateTime IssueDate { get; set; }
        public DateTime DueDate { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }

        public InvoiceType Type { get; set; }
        public InvoiceStatus Status { get; set; }
        public DateTime? PaymentDate { get; set; }

        [MaxLength(100)]
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }

        [MaxLength(100)]
        public string? ModifiedBy { get; set; }
        public DateTime? ModifiedAt { get; set; }

        [MaxLength(100)]
        public string? DeletedBy { get; set; }
        public DateTime? DeletedAt { get; set; }
        public bool IsDeleted { get; set; }
    }
}
