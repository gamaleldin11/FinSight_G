using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BackEnd.Models
{
    /// <summary>
    /// Represents a customer support ticket submitted via the support contact form.
    /// Users can request admin privileges or ask for help.
    /// </summary>
    public class SupportTicket
    {
        [Key]
        public int Id { get; set; }

        [MaxLength(450)]
        public string? UserId { get; set; }

        [ForeignKey("UserId")]
        public ApplicationUser? User { get; set; }

        [Required]
        [MaxLength(255)]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [MaxLength(255)]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        [MaxLength(500)]
        public string Subject { get; set; } = string.Empty;

        [Required]
        [MaxLength(4000)]
        public string Message { get; set; } = string.Empty;

        /// <summary>
        /// Whether the user is requesting to be elevated to Admin role.
        /// </summary>
        public bool RequestAdminPrivileges { get; set; } = false;

        /// <summary>
        /// Ticket status: Open, InProgress, Resolved, Closed
        /// </summary>
        [MaxLength(50)]
        public string Status { get; set; } = "Open";

        /// <summary>
        /// Admin's response to the ticket.
        /// </summary>
        [MaxLength(4000)]
        public string? AdminResponse { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
