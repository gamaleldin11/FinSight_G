using System.Security.Claims;
using BackEnd.Context;
using BackEnd.DTOs.Commands;
using BackEnd.DTOs.Queries;
using BackEnd.Models;
using BackEnd.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.SignalR;
using BackEnd.Hubs;

namespace BackEnd.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AccountController : ControllerBase
    {
        public UserManager<ApplicationUser> UserManager { get; }
        public ITokenService TokenService { get; }
        public FinSightContext Context { get; }
        private readonly IGoogleAuthService _googleAuthService;
        private readonly IAggregationHelper _aggregationHelper;
        private readonly ILogger<AccountController> _logger;
        private readonly IHubContext<FinSightHub, IFinSightClient> _hubContext;

        public AccountController(
            UserManager<ApplicationUser> userManager,
            ITokenService tokenService,
            FinSightContext context,
            IGoogleAuthService googleAuthService,
            IAggregationHelper aggregationHelper,
            ILogger<AccountController> logger,
            IHubContext<FinSightHub, IFinSightClient> hubContext)
        {
            UserManager = userManager;
            TokenService = tokenService;
            Context = context;
            _googleAuthService = googleAuthService;
            _aggregationHelper = aggregationHelper;
            _logger = logger;
            _hubContext = hubContext;
        }

        // ─────────────────────────────────────────────
        // GOOGLE SIGN-IN
        // ─────────────────────────────────────────────

        /// <summary>
        /// Validates a Google ID token (from the GSI client-side library).
        /// - If the user already exists → issues JWT (cookie + JSON) and returns role.
        /// - If the user is new → returns isNewUser: true with profile info so the
        ///   frontend can redirect to the role-selection registration page.
        /// </summary>
        [HttpPost("google-login")]
        public async Task<IActionResult> GoogleLogin([FromBody] GoogleLoginDTO dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var payload = await _googleAuthService.ValidateGoogleTokenAsync(dto.IdToken);
            if (payload == null)
                return BadRequest(new { message = "Invalid or expired Google token." });

            var email = payload.Email;
            var name  = payload.Name;

            // Try to find existing user by email
            var user = await UserManager.FindByEmailAsync(email);

            if (user == null)
            {
                // New user — ask the frontend to redirect to role selection
                return Ok(new
                {
                    isNewUser = true,
                    email,
                    name,
                    idToken = dto.IdToken   // pass back so google-register can use it
                });
            }

            // Existing user — issue JWT
            var roles = await UserManager.GetRolesAsync(user);
            var token = TokenService.GenerateToken(user, roles);

            // Set HTTP-only cookie (XSS-safe storage)
            TokenService.SetJwtCookie(Response, token);

            return Ok(new
            {
                isNewUser = false,
                token     = token.token,
                expiresAt = token.expiresAt,
                role      = roles.FirstOrDefault() ?? string.Empty
            });
        }

        /// <summary>
        /// Completes registration for a NEW Google user by creating their account
        /// with the chosen role. Admin role is explicitly forbidden.
        /// </summary>
        [HttpPost("google-register")]
        public async Task<IActionResult> GoogleRegister([FromBody] GoogleRegisterDTO dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            // Hard security guard — Admin can never be self-assigned
            if (dto.Role.Equals("Admin", StringComparison.OrdinalIgnoreCase))
                return BadRequest(new { message = "The Admin role cannot be self-assigned." });

            var payload = await _googleAuthService.ValidateGoogleTokenAsync(dto.IdToken);
            if (payload == null)
                return BadRequest(new { message = "Invalid or expired Google token." });

            var email = payload.Email;
            var name  = payload.Name ?? email;

            // Check if user already exists (race condition guard)
            var existing = await UserManager.FindByEmailAsync(email);
            if (existing != null)
            {
                var existingRoles = await UserManager.GetRolesAsync(existing);
                var existingToken = TokenService.GenerateToken(existing, existingRoles);
                TokenService.SetJwtCookie(Response, existingToken);
                return Ok(new
                {
                    token     = existingToken.token,
                    expiresAt = existingToken.expiresAt,
                    role      = existingRoles.FirstOrDefault() ?? string.Empty
                });
            }

            // Build a safe, unique username from the email local-part
            var baseUserName = email.Split('@')[0].Replace(".", "_").Replace("+", "_");
            var userName = await EnsureUniqueUserNameAsync(baseUserName);

            var user = new ApplicationUser
            {
                FullName  = name,
                UserName  = userName,
                Email     = email,
                CreatedBy = userName,
                CreatedAt = DateTime.UtcNow,
                IsDeleted = false
            };

            // Owner role creates a seeded company
            if (dto.Role == "Owner")
            {
                var company = new Company
                {
                    Name          = $"{name}'s Company",
                    Industry      = "General",
                    EmployeeCount = 1,
                    Description   = "Default company profile",
                    CashBalance   = 10000,
                    CashThreshold = 3000,
                    CreatedBy     = userName,
                    CreatedAt     = DateTime.UtcNow,
                    IsDeleted     = false
                };

                await Context.Companies.AddAsync(company);
                await Context.SaveChangesAsync();
                user.CompanyId = company.CompanyId;

                // Seed transaction history from template company (ID 789)
                var templateTx = await Context.Transactions
                    .Where(t => t.CompanyId == 789 && !t.IsDeleted)
                    .ToListAsync();

                if (templateTx.Any())
                {
                    var rng = new Random();
                    var seededTx = templateTx.Select(t => new Transaction
                    {
                        CompanyId      = company.CompanyId,
                        Date           = t.Date,
                        Amount         = Math.Round(t.Amount * (decimal)(0.85 + rng.NextDouble() * 0.3), 2),
                        Type           = t.Type,
                        Category       = t.Category,
                        Description    = t.Description,
                        VendorCustomer = t.VendorCustomer,
                        Balance        = t.Balance,
                        CostBehavior   = t.CostBehavior,
                        AccountNumber  = t.AccountNumber,
                        CreatedBy      = userName,
                        CreatedAt      = DateTime.UtcNow,
                        IsDeleted      = false
                    }).ToList();
                    await Context.Transactions.AddRangeAsync(seededTx);
                    await Context.SaveChangesAsync();

                    // Build this company's own daily aggregates from its seeded transactions
                    // so the dashboard chart and forecasts work from day one.
                    await _aggregationHelper.RebuildAggregatesForCompanyAsync(company.CompanyId);
                }
            }

            // Google-authenticated users don't set a password — generate a strong random one
            var randomPassword = Guid.NewGuid().ToString("N") + "!Aa1";
            var result = await UserManager.CreateAsync(user, randomPassword);
            if (!result.Succeeded)
                return BadRequest(result.Errors.Select(e => e.Description).ToArray());

            await UserManager.AddToRoleAsync(user, dto.Role);

            var roles = await UserManager.GetRolesAsync(user);
            var token = TokenService.GenerateToken(user, roles);
            TokenService.SetJwtCookie(Response, token);

            await _hubContext.Clients.All.ReceiveUserUpdate();

            return Ok(new
            {
                token     = token.token,
                expiresAt = token.expiresAt,
                role      = roles.FirstOrDefault() ?? string.Empty
            });
        }

        /// <summary>
        /// Clears the JWT HTTP-only cookie (server-side logout).
        /// </summary>
        [Authorize]
        [HttpPost("logout")]
        public IActionResult Logout()
        {
            TokenService.ClearJwtCookie(Response);
            return Ok(new { message = "Logged out successfully." });
        }

        // ─────────────────────────────────────────────
        // TRADITIONAL AUTH
        // ─────────────────────────────────────────────

        [Authorize(Roles = "Admin")] // only an existing Admin may mint another Admin
        [HttpPost("admin")]
        public async Task<IActionResult> RegisterAdmin(RegisterDTO inputUser)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var user = new ApplicationUser
            {
                FullName = inputUser.FullName,
                UserName = inputUser.UserName,
                Email    = inputUser.Email
            };

            var result = await UserManager.CreateAsync(user, inputUser.Password);
            if (result.Succeeded)
            {
                await UserManager.AddToRoleAsync(user, "Admin");
                await _hubContext.Clients.All.ReceiveUserUpdate();
                return Created();
            }

            return BadRequest(result.Errors.Select(e => e.Description).ToArray());
        }

        [HttpPost("Register")]
        public async Task<IActionResult> RegisterUser(RegisterDTO inputUser)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var user = new ApplicationUser
            {
                FullName  = inputUser.FullName,
                UserName  = inputUser.UserName,
                Email     = inputUser.Email,
                CreatedBy = inputUser.UserName,
                CreatedAt = DateTime.UtcNow,
                IsDeleted = false
            };

            if (inputUser.Role == "Owner")
            {
                var company = new Company
                {
                    Name          = $"{inputUser.FullName}'s Company",
                    Industry      = "General",
                    EmployeeCount = 1,
                    Description   = "Default company profile",
                    CashBalance   = 10000,
                    CashThreshold = 3000,
                    CreatedBy     = inputUser.UserName,
                    CreatedAt     = DateTime.UtcNow,
                    IsDeleted     = false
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
                        CompanyId      = company.CompanyId,
                        Date           = t.Date,
                        Amount         = Math.Round(t.Amount * (decimal)(0.85 + random.NextDouble() * 0.3), 2),
                        Type           = t.Type,
                        Category       = t.Category,
                        Description    = t.Description,
                        VendorCustomer = t.VendorCustomer,
                        Balance        = t.Balance,
                        CostBehavior   = t.CostBehavior,
                        AccountNumber  = t.AccountNumber,
                        CreatedBy      = inputUser.UserName ?? "System",
                        CreatedAt      = DateTime.UtcNow,
                        IsDeleted      = false
                    }).ToList();

                    await Context.Transactions.AddRangeAsync(companyTransactions);
                    await Context.SaveChangesAsync();

                    // Build this company's own daily aggregates from its seeded transactions.
                    await _aggregationHelper.RebuildAggregatesForCompanyAsync(company.CompanyId);
                }
            }

            var result = await UserManager.CreateAsync(user, inputUser.Password);
            if (result.Succeeded)
            {
                await UserManager.AddToRoleAsync(user, inputUser.Role);
                await _hubContext.Clients.All.ReceiveUserUpdate();
                return Created();
            }

            return BadRequest(result.Errors.Select(e => e.Description).ToArray());
        }

        [HttpPost("Login")]
        public async Task<IActionResult> LogInUser(LoginDTO inputUser)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            // Find user by Email first, fallback to Username
            var user = await UserManager.FindByEmailAsync(inputUser.UserName)
                       ?? await UserManager.FindByNameAsync(inputUser.UserName);

            if (user != null)
            {
                var exists = await UserManager.CheckPasswordAsync(user, inputUser.Password);
                if (exists)
                {
                    var roles  = await UserManager.GetRolesAsync(user);
                    var result = TokenService.GenerateToken(user, roles);

                    // Set HTTP-only cookie in addition to the JSON response
                    TokenService.SetJwtCookie(Response, result);

                    return Ok(result);
                }
            }

            return BadRequest("User name or Password is invalid");
        }

        /// <summary>
        /// [Jira Task: KAN-123 &amp; KAN-162 / US-6.2 &amp; US-10.2]
        /// Retrieves the profile information for the currently authenticated user.
        /// Includes details about their associated company, cash balance, and threshold.
        /// </summary>
        [Authorize]
        [HttpGet("profile")]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> GetProfile()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            var user = await Context.Users
                .Include(u => u.Company)
                .FirstOrDefaultAsync(u => u.Id == userId && !u.IsDeleted);

            if (user == null)
                return NotFound("User profile not found.");

            var roles = await UserManager.GetRolesAsync(user);

            var result = new UserProfileDTO
            {
                FullName      = user.FullName,
                Email         = user.Email ?? string.Empty,
                UserName      = user.UserName ?? string.Empty,
                Role          = roles.FirstOrDefault() ?? "User",
                CompanyName   = user.Company?.Name ?? "No Company Associated",
                HasCompany    = user.CompanyId != null,
                CashBalance   = user.Company?.CashBalance ?? 0,
                CashThreshold = user.Company?.CashThreshold ?? 0
            };

            return Ok(result);
        }

        [Authorize(Roles = "Owner")] // company settings are Owner-only
        [HttpPut("company/cash-threshold")]
        public async Task<IActionResult> UpdateCashThreshold([FromBody] UpdateCashThresholdRequest request)
        {
            if (request == null || request.CashThreshold < 0)
                return BadRequest("A valid cash threshold is required.");

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            var user = await Context.Users
                .Include(u => u.Company)
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (user?.CompanyId == null)
                return BadRequest("The current user is not associated with a company.");

            var company = await Context.Companies.FirstOrDefaultAsync(c => c.CompanyId == user.CompanyId.Value);
            if (company == null)
                return NotFound("Company not found.");

            company.CashThreshold = request.CashThreshold;
            company.ModifiedAt    = DateTime.UtcNow;
            company.ModifiedBy    = user.UserName ?? "System";
            await Context.SaveChangesAsync();

            return Ok(new { Message = "Cash threshold updated successfully.", CashThreshold = company.CashThreshold });
        }

        /// <summary>
        /// Authenticated self-service password change. The user is resolved from the JWT,
        /// never from a client-supplied username, and must prove knowledge of the current
        /// password. (Replaces the previous anonymous endpoint that reset any account to a
        /// hardcoded password.)
        /// </summary>
        [Authorize]
        [HttpPost("change-password")]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDTO dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            var user = await UserManager.FindByIdAsync(userId);
            if (user == null)
                return Unauthorized();

            var result = await UserManager.ChangePasswordAsync(user, dto.CurrentPassword, dto.NewPassword);
            if (!result.Succeeded)
                return BadRequest(result.Errors.Select(e => e.Description).ToArray());

            return Ok(new { message = "Password changed successfully." });
        }

        // ─────────────────────────────────────────────
        // HELPERS
        // ─────────────────────────────────────────────

        /// <summary>Ensures the generated username is unique by appending a counter if needed.</summary>
        private async Task<string> EnsureUniqueUserNameAsync(string baseName)
        {
            var candidate = baseName;
            var counter   = 1;
            while (await UserManager.FindByNameAsync(candidate) != null)
                candidate = $"{baseName}{counter++}";
            return candidate;
        }
    }
}
