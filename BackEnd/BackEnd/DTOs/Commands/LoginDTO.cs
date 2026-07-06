using System.ComponentModel.DataAnnotations;

namespace BackEnd.DTOs.Commands
{
    public class LoginDTO
    {
        [Required(ErrorMessage ="the UserName is Required")]
        public string UserName { get; set; }
        [Required(ErrorMessage = "the Password is Required")]

        public string Password { get; set; }
    }
}
