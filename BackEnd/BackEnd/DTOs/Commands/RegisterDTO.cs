using System.ComponentModel.DataAnnotations;

namespace BackEnd.DTOs.Commands
{
    public class RegisterDTO
    {
        [Required(ErrorMessage = "Please Enter the UserName")]
        public string FullName { get; set; }
        [Required(ErrorMessage ="Please Enter the UserName")]
        public string UserName { get; set; }
        [Required(ErrorMessage = "Please Enter the Email")]
        [EmailAddress(ErrorMessage = "Please Enter a valid Email")]

        public string Email { get; set; }
        [Required(ErrorMessage = "Please Enter the Password")]
        [MinLength(8, ErrorMessage = "Password must be at least 8 characters")]

        public string Password { get; set; }
        [Required(ErrorMessage = "Please Enter the confirm Password")]
        [Compare("Password",ErrorMessage ="the Password and the Confirm Password Doesn't match")]
        public string ConfirmPassword { get; set; }

    }
}
