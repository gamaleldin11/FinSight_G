using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BackEnd.Models
{
    public class Company
    {
        public int CompanyId { get; set; }
        [Required(ErrorMessage ="The Company Name is Required")]
        [MaxLength(100)]
        public string Name { get; set; }
        [MaxLength(100)]

        public string Industry { get; set; }
        public int EmployeeCount { get; set; }
        [MaxLength(300)]

        public string Description { get; set; }
        [Column(TypeName = "decimal(18,2)")]

        public decimal  CashBalance { get; set; }
        [Column(TypeName = "decimal(18,2)")]

        public decimal CashThreshold { get; set; }

        public DateTime? SimulatedToday { get; set; }

        public ICollection<Transaction> Transactions { get; set; }
        = new List<Transaction>();

        public ICollection<Forecast> Forecasts { get; set; }
            = new List<Forecast>();

        public ICollection<Alert> Alerts { get; set; }
            = new List<Alert>();

        public ICollection<ChatHistory> ChatHistories { get; set; }
            = new List<ChatHistory>();

        public ICollection<ApplicationUser> Users { get; set; }
            = new List<ApplicationUser>();

        public ICollection<InvoiceBill> InvoiceBills { get; set; }
            = new List<InvoiceBill>();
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
