using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BackEnd.Models
{
    public class Alert
    {
        public int AlertId { get; set; }
        [ForeignKey("Company")]
        public int? CompanyId { get; set; }

        public Company Company { get; set; } = null!;

        public AlertType AlertType { get; set; }

        public AlertSeverity Severity { get; set; }
        [Required(ErrorMessage = "the alert message is required")]
        [MaxLength(500)]
        public string Message { get; set; } = string.Empty;
        [MaxLength(500)]

        public string SuggestedAction { get; set; } = string.Empty;

        public bool IsRead { get; set; }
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
