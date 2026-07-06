using System.ComponentModel.DataAnnotations;

namespace BackEnd.DTOs.Commands
{
    public class ChangePasswordDTO
    {
        [Required(ErrorMessage = "Please enter your current password")]
        public string CurrentPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter a new password")]
        [MinLength(8, ErrorMessage = "Password must be at least 8 characters")]
        public string NewPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please confirm the new password")]
        [Compare("NewPassword", ErrorMessage = "The new password and confirmation don't match")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
