using System.ComponentModel.DataAnnotations;

namespace BackEnd.DTOs.Commands
{
    /// <summary>Owner provisions a brand-new accountant account for their company.</summary>
    public class ProvisionAccountantDto
    {
        [Required(ErrorMessage = "Please enter the accountant's full name")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter an email")]
        [EmailAddress(ErrorMessage = "Please enter a valid email")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter a temporary password")]
        [MinLength(8, ErrorMessage = "Password must be at least 8 characters")]
        public string Password { get; set; } = string.Empty;
    }

    /// <summary>Owner links an already-registered, company-less accountant by email.</summary>
    public class InviteAccountantDto
    {
        [Required(ErrorMessage = "Please enter the accountant's email")]
        [EmailAddress(ErrorMessage = "Please enter a valid email")]
        public string Email { get; set; } = string.Empty;
    }
}
