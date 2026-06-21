using BackEnd.DTOs.Commands;
using BackEnd.Models;
using BackEnd.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace BackEnd.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AccountController : ControllerBase
    {
        public UserManager<ApplicationUser> UserManager { get; }
        public ITokenService TokenService { get; }

        public AccountController(UserManager<ApplicationUser> userManager, ITokenService tokenService)
        {
            UserManager = userManager;
            TokenService = tokenService;
        }
        [HttpPost("admin")]
        public async Task<IActionResult> RegisterAdmin(RegisterDTO inputUser)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }
            var user = new ApplicationUser {FullName=inputUser.FullName, UserName = inputUser.UserName, 
                Email = inputUser.Email };
            var result = await UserManager.CreateAsync(user, inputUser.Password);
            if (result.Succeeded)
            {
                await UserManager.AddToRoleAsync(user, "Admin");
                return Created();
            }
            else
            {
                return StatusCode(StatusCodes.Status500InternalServerError);

            }
        }
        [HttpPost("Register")]
        public async Task<IActionResult> RegisterUser(RegisterDTO inputUser)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }
            var user = new ApplicationUser { FullName = inputUser.FullName, UserName = inputUser.UserName, Email = inputUser.Email };
            var result = await UserManager.CreateAsync(user, inputUser.Password);
            if (result.Succeeded)
            {
                await UserManager.AddToRoleAsync(user, "Owner");
                return Created();
            }
            else
            {
                return StatusCode(StatusCodes.Status500InternalServerError);

            }

        }
        [HttpPost("Login")]
        public async Task<IActionResult> LogInUser(LoginDTO inputUser)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }
            var user = await UserManager.FindByNameAsync(inputUser.UserName);
            if (user != null)
            {

                var exists = await UserManager.CheckPasswordAsync(user, inputUser.Password);
                if (exists)
                {
                    var roles = await UserManager.GetRolesAsync(user);

                    var result = TokenService.GenerateToken(user, roles);
                    return Ok(result);
                }
            }
            return BadRequest("User name or Password is invalid");
        }
    }
}
