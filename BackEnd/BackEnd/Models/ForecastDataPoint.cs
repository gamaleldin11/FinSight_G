using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BackEnd.Models
{
    public class ForecastDataPoint
    {
        public int ForecastDataPointId { get; set; }
        
        [ForeignKey("Forecast")]
        public int ForecastId { get; set; }
        public Forecast Forecast { get; set; } = null!;

        public DateTime Date { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Value { get; set; }

        public bool IsPredicted { get; set; }
    }
}
