using BackEnd.Context;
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
        public FinSightContext Context { get; }

        public AccountController(
            UserManager<ApplicationUser> userManager,
            ITokenService tokenService,
            FinSightContext context)
        {
            UserManager = userManager;
            TokenService = tokenService;
            Context = context;
        }

        [HttpPost("admin")]
        public async Task<IActionResult> RegisterAdmin(RegisterDTO inputUser)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var user = new ApplicationUser
            {
                FullName = inputUser.FullName,
                UserName = inputUser.UserName,
                Email = inputUser.Email
            };

            var result = await UserManager.CreateAsync(user, inputUser.Password);
            if (result.Succeeded)
            {
                await UserManager.AddToRoleAsync(user, "Admin");
                return Created();
            }

            return StatusCode(StatusCodes.Status500InternalServerError);
        }

        [HttpPost("Register")]
        public async Task<IActionResult> RegisterUser(RegisterDTO inputUser)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var company = new Company
            {
                Name = $"{inputUser.FullName}'s Company",
                Industry = "General",
                EmployeeCount = 1,
                Description = "Default company profile",
                CashBalance = 10000,
                CashThreshold = 3000,
                CreatedBy = inputUser.UserName,
                CreatedAt = DateTime.UtcNow,
                IsDeleted = false
            };

            await Context.Companies.AddAsync(company);
            await Context.SaveChangesAsync();

            var user = new ApplicationUser
            {
                FullName = inputUser.FullName,
                UserName = inputUser.UserName,
                Email = inputUser.Email,
                CompanyId = company.CompanyId,
                CreatedBy = inputUser.UserName,
                CreatedAt = DateTime.UtcNow,
                IsDeleted = false
            };

            var result = await UserManager.CreateAsync(user, inputUser.Password);
            if (result.Succeeded)
            {
                await UserManager.AddToRoleAsync(user, "Owner");
                return Created();
            }

            return StatusCode(StatusCodes.Status500InternalServerError);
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
