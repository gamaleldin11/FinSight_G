using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BackEnd.Models
{
    public class ChatHistory
    {
        [Key]
        public int ChatId { get; set; }
        [ForeignKey("Company")]
        public int? CompanyId { get; set; }

        public Company Company { get; set; } = null!;

        [ForeignKey("CreatedByUser")]

        public string CreatedByUserId { get; set; } = string.Empty;

        public ApplicationUser CreatedByUser { get; set; } = null!;
        [MaxLength(255)]
        public string SessionId { get; set; } = string.Empty;
        [MaxLength(500)]

        public string Question { get; set; } = string.Empty;
        [MaxLength(2000)]
        public string AIResponse { get; set; } = string.Empty;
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
