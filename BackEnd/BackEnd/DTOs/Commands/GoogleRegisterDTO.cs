using System.ComponentModel.DataAnnotations;

namespace BackEnd.DTOs.Commands
{
    /// <summary>
    /// Payload sent when a NEW Google user completes role-selection registration.
    /// The Admin role is explicitly forbidden here to enforce RBAC security.
    /// </summary>
    public class GoogleRegisterDTO
    {
        [Required(ErrorMessage = "Google ID token is required")]
        public string IdToken { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please select a Role")]
        [RegularExpression("^(Owner|Accountant)$",
            ErrorMessage = "Role must be either 'Owner' or 'Accountant'. Admin cannot be self-assigned.")]
        public string Role { get; set; } = "Owner";
    }
}
