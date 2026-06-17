using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BackEnd.Models
{
    public class ApplicationUser:IdentityUser
    {
        [Required(ErrorMessage ="User Full Name is Required")]
        [MaxLength(255)]
        public string FullName { get; set; }
        [ForeignKey("Company")]
        public int? CompanyId { get; set; }
        public Company Company { get; set; } = null;
        public ICollection<ChatHistory> ChatHistories { get; set; } = new List<ChatHistory>();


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
