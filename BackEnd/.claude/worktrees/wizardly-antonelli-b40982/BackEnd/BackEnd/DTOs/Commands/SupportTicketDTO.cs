using System.ComponentModel.DataAnnotations;

namespace BackEnd.DTOs.Commands
{
    /// <summary>
    /// Payload for submitting a customer support ticket.
    /// </summary>
    public class SupportTicketDTO
    {
        [Required(ErrorMessage = "Full name is required")]
        [MaxLength(255)]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Please enter a valid email address")]
        [MaxLength(255)]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Subject is required")]
        [MaxLength(500)]
        public string Subject { get; set; } = string.Empty;

        [Required(ErrorMessage = "Message is required")]
        [MaxLength(4000)]
        public string Message { get; set; } = string.Empty;

        /// <summary>
        /// Set to true if the user wants to request Admin privileges elevation.
        /// </summary>
        public bool RequestAdminPrivileges { get; set; } = false;
    }
}
