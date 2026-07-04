using System.ComponentModel.DataAnnotations;

namespace BackEnd.DTOs.Commands
{
    /// <summary>
    /// Payload sent from the Angular frontend after a Google Sign-In for an EXISTING user.
    /// Contains the id_token returned by Google's GSI library.
    /// </summary>
    public class GoogleLoginDTO
    {
        [Required(ErrorMessage = "Google ID token is required")]
        public string IdToken { get; set; } = string.Empty;
    }
}
