using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BackEnd.Models
{
    public class Forecast
    {
        public int ForecastId { get; set; }
        [ForeignKey("Company")]
        public int? CompanyId { get; set; }

        public Company Company { get; set; } = null!;

        public DateTime ForecastDate { get; set; }
        [Column(TypeName = "decimal(18,2)")]

        public decimal Cash30Days { get; set; }
        [Column(TypeName = "decimal(18,2)")]

        public decimal Cash60Days { get; set; }
        [Column(TypeName = "decimal(18,2)")]

        public decimal Cash90Days { get; set; }
        [Column(TypeName = "decimal(18,2)")]

        public decimal Revenue30Days { get; set; }
        [Column(TypeName = "decimal(18,2)")]

        public decimal Expense30Days { get; set; }

        public RiskLevel RiskLevel { get; set; }
        [MaxLength(2000)]

        public string AIExplanation { get; set; } = string.Empty;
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

        public ICollection<ForecastDataPoint> DataPoints { get; set; } = new List<ForecastDataPoint>();
    }
}
