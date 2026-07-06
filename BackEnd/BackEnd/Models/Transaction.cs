using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BackEnd.Models
{
    public class Transaction
    {
        public int TransactionId { get; set; }

        [ForeignKey("Company")]
        public int? CompanyId { get; set; }

        public Company Company { get; set; } = null!;

        public DateTime Date { get; set; }

        [MaxLength(50)]
        public string AccountNumber { get; set; } = string.Empty;

        public TransactionType Type { get; set; }   //Revenue,Expense 
        [Column(TypeName = "decimal(18,2)")]

        public decimal Amount { get; set; }
        [MaxLength(100)]

        public string Category { get; set; } = string.Empty;
        [MaxLength(500)]

        public string Description { get; set; } = string.Empty;
        [MaxLength(100)]

        public string VendorCustomer { get; set; } = string.Empty;

        [Column(TypeName = "decimal(18,2)")]
        public decimal? Balance { get; set; }

        [MaxLength(100)]

        public string CreatedBy { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        [MaxLength(100)]

        public string? ModifiedBy { get; set; }
        public DateTime? ModifiedAt { get; set; }
        [MaxLength(100)]

        public string? DeletedBy { get; set; }
        public DateTime? DeletedAt { get; set; }
        public CostBehavior? CostBehavior { get; set; }
        public bool IsDeleted { get; set; }
    }
}
