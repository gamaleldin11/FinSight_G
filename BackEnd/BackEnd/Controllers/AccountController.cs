using System.Security.Claims;
using BackEnd.Context;
using BackEnd.DTOs.Commands;
using BackEnd.DTOs.Queries;
using BackEnd.Models;
using BackEnd.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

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

            return BadRequest(result.Errors.Select(e => e.Description).ToArray());
        }

        [HttpPost("Register")]
        public async Task<IActionResult> RegisterUser(RegisterDTO inputUser)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }
            var user = new ApplicationUser
            {
                FullName = inputUser.FullName,
                UserName = inputUser.UserName,
                Email = inputUser.Email,
                CreatedBy = inputUser.UserName,
                CreatedAt = DateTime.UtcNow,
                IsDeleted = false
            };
            if (inputUser.Role == "Owner")
            {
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
                user.CompanyId = company.CompanyId;

                // Seed own unique, non-overlapping transaction history based on the template (Company 789)
                var templateTransactions = await Context.Transactions
                    .Where(t => t.CompanyId == 789 && !t.IsDeleted)
                    .ToListAsync();

                if (templateTransactions.Any())
                {
                    var random = new Random();
                    var companyTransactions = templateTransactions.Select(t => new Transaction
                    {
                        CompanyId = company.CompanyId,
                        Date = t.Date,
                        Amount = Math.Round(t.Amount * (decimal)(0.85 + random.NextDouble() * 0.3), 2), // Unique +/- 15% variation
                        Type = t.Type,
                        Category = t.Category,
                        Description = t.Description,
                        VendorCustomer = t.VendorCustomer,
                        Balance = t.Balance,
                        CostBehavior = t.CostBehavior,
                        AccountNumber = t.AccountNumber,
                        CreatedBy = inputUser.UserName ?? "System",
                        CreatedAt = DateTime.UtcNow,
                        IsDeleted = false
                    }).ToList();

                    await Context.Transactions.AddRangeAsync(companyTransactions);
                    await Context.SaveChangesAsync();
                }
            }


            var result = await UserManager.CreateAsync(user, inputUser.Password);
            if (result.Succeeded)
            {
                await UserManager.AddToRoleAsync(user, inputUser.Role);
                return Created();
            }

            return BadRequest(result.Errors.Select(e => e.Description).ToArray());
        }

        [HttpPost("Login")]
        public async Task<IActionResult> LogInUser(LoginDTO inputUser)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            // Find user by Email first, fallback to Username
            var user = await UserManager.FindByEmailAsync(inputUser.UserName)
                       ?? await UserManager.FindByNameAsync(inputUser.UserName);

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

        /// <summary>
        /// [Jira Task: KAN-123 & KAN-162 / US-6.2 & US-10.2]
        /// Retrieves the profile information for the currently authenticated user.
        /// Includes details about their associated company, cash balance, and threshold to support front-end state rendering.
        /// </summary>
        /// <returns>A UserProfileDTO with user and company details.</returns>
        [Authorize]
        [HttpGet("profile")]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> GetProfile()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var user = await Context.Users
                .Include(u => u.Company)
                .FirstOrDefaultAsync(u => u.Id == userId && !u.IsDeleted);

            if (user == null)
            {
                return NotFound("User profile not found.");
            }

            var roles = await UserManager.GetRolesAsync(user);

            var result = new UserProfileDTO
            {
                FullName = user.FullName,
                Email = user.Email ?? string.Empty,
                UserName = user.UserName ?? string.Empty,
                Role = roles.FirstOrDefault() ?? "User",
                CompanyName = user.Company?.Name ?? "No Company Associated",
                CashBalance = user.Company?.CashBalance ?? 0,
                CashThreshold = user.Company?.CashThreshold ?? 0
            };

            return Ok(result);
        }

        [Authorize]
        [HttpPut("company/cash-threshold")]
        public async Task<IActionResult> UpdateCashThreshold([FromBody] UpdateCashThresholdRequest request)
        {
            if (request == null || request.CashThreshold < 0)
            {
                return BadRequest("A valid cash threshold is required.");
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var user = await Context.Users
                .Include(u => u.Company)
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (user?.CompanyId == null)
            {
                return BadRequest("The current user is not associated with a company.");
            }

            var company = await Context.Companies.FirstOrDefaultAsync(c => c.CompanyId == user.CompanyId.Value);
            if (company == null)
            {
                return NotFound("Company not found.");
            }

            company.CashThreshold = request.CashThreshold;
            company.ModifiedAt = DateTime.UtcNow;
            company.ModifiedBy = user.UserName ?? "System";
            await Context.SaveChangesAsync();

            return Ok(new { Message = "Cash threshold updated successfully.", CashThreshold = company.CashThreshold });
        }

        [HttpPost("ResetPassword")]
        public async Task<IActionResult> ResetPassword(string username)
        {
            var user = await UserManager.FindByNameAsync(username);
            if (user == null) return NotFound("User not found.");

            var token = await UserManager.GeneratePasswordResetTokenAsync(user);
            var result = await UserManager.ResetPasswordAsync(user, token, "Gamal123!");

            if (result.Succeeded) return Ok("Password successfully reset to: Gamal123!");

            return BadRequest(result.Errors);
        }
    }
}
