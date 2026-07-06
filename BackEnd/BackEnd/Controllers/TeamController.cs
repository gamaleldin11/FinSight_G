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
    /// <summary>
    /// Owner-only management of the accountants attached to the Owner's company.
    /// The target CompanyId is always the authenticated Owner's tenant — never client-supplied.
    /// </summary>
    [ApiController]
    [Route("api/team")]
    [Authorize(Roles = "Owner")]
    public class TeamController : ControllerBase
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ITenantService _tenant;
        private readonly ILogger<TeamController> _logger;
        private readonly IHubContext<FinSightHub, IFinSightClient> _hubContext;

        public TeamController(
            UserManager<ApplicationUser> userManager, 
            ITenantService tenant, 
            ILogger<TeamController> logger,
            IHubContext<FinSightHub, IFinSightClient> hubContext)
        {
            _userManager = userManager;
            _tenant = tenant;
            _logger = logger;
            _hubContext = hubContext;
        }

        // GET /api/team/accountants
        [HttpGet("accountants")]
        public async Task<IActionResult> GetAccountants()
        {
            if (_tenant.CompanyId is not int companyId)
                return BadRequest(new { message = "Your account is not associated with a company." });

            var users = await _userManager.Users
                .Where(u => u.CompanyId == companyId && !u.IsDeleted)
                .ToListAsync();

            var result = new List<AccountantDto>();
            foreach (var u in users)
            {
                if ((await _userManager.GetRolesAsync(u)).Contains("Accountant"))
                    result.Add(ToDto(u));
            }
            return Ok(result);
        }

        // POST /api/team/accountants  — provision a brand-new accountant account
        [HttpPost("accountants")]
        public async Task<IActionResult> ProvisionAccountant([FromBody] ProvisionAccountantDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            if (_tenant.CompanyId is not int companyId)
                return BadRequest(new { message = "Your account is not associated with a company." });

            if (await _userManager.FindByEmailAsync(dto.Email) != null)
                return Conflict(new { message = "A user with this email already exists. Use 'invite existing' instead." });

            var baseUserName = dto.Email.Split('@')[0].Replace(".", "_").Replace("+", "_");
            var user = new ApplicationUser
            {
                FullName = dto.FullName,
                UserName = await EnsureUniqueUserNameAsync(baseUserName),
                Email = dto.Email,
                CompanyId = companyId,
                CreatedBy = User.Identity?.Name ?? "Owner",
                CreatedAt = DateTime.UtcNow,
                IsDeleted = false
            };

            var result = await _userManager.CreateAsync(user, dto.Password);
            if (!result.Succeeded)
                return BadRequest(result.Errors.Select(e => e.Description).ToArray());

            await _userManager.AddToRoleAsync(user, "Accountant");
            _logger.LogInformation("Owner provisioned accountant {Email} for company {CompanyId}.", dto.Email, companyId);
            return Ok(ToDto(user));
        }

        // POST /api/team/accountants/invite  — link an existing, company-less accountant by email
        [HttpPost("accountants/invite")]
        public async Task<IActionResult> InviteAccountant([FromBody] InviteAccountantDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            if (_tenant.CompanyId is not int companyId)
                return BadRequest(new { message = "Your account is not associated with a company." });

            var user = await _userManager.FindByEmailAsync(dto.Email);
            if (user == null || user.IsDeleted)
                return NotFound(new { message = "No registered user found with that email." });

            if (!(await _userManager.GetRolesAsync(user)).Contains("Accountant"))
                return BadRequest(new { message = "That user is not an accountant." });

            if (user.CompanyId != null && user.CompanyId != companyId)
                return Conflict(new { message = "That accountant is already assigned to another company." });

            user.CompanyId = companyId;
            await _userManager.UpdateAsync(user);
            _logger.LogInformation("Owner linked existing accountant {Email} to company {CompanyId}.", dto.Email, companyId);
            
            if (!string.IsNullOrEmpty(user.Email))
            {
                await _hubContext.Clients.All.ForceProfileReload(user.Email);
            }

            return Ok(ToDto(user));
        }

        // DELETE /api/team/accountants/{id}  — unassign an accountant from the Owner's company
        [HttpDelete("accountants/{id}")]
        public async Task<IActionResult> RemoveAccountant(string id)
        {
            if (_tenant.CompanyId is not int companyId)
                return BadRequest(new { message = "Your account is not associated with a company." });

            var user = await _userManager.FindByIdAsync(id);
            if (user == null || user.CompanyId != companyId || user.IsDeleted)
                return NotFound();

            if (!(await _userManager.GetRolesAsync(user)).Contains("Accountant"))
                return BadRequest(new { message = "That user is not an accountant." });

            user.CompanyId = null; // detach from the company; the account itself is preserved
            await _userManager.UpdateAsync(user);
            _logger.LogInformation("Owner unassigned accountant {UserId} from company {CompanyId}.", id, companyId);
            
            if (!string.IsNullOrEmpty(user.Email))
            {
                await _hubContext.Clients.All.ForceProfileReload(user.Email);
            }

            return Ok(new { message = "Accountant removed from your company." });
        }

        private static AccountantDto ToDto(ApplicationUser u) => new()
        {
            Id = u.Id,
            FullName = u.FullName,
            Email = u.Email ?? string.Empty,
            UserName = u.UserName ?? string.Empty
        };

        private async Task<string> EnsureUniqueUserNameAsync(string baseName)
        {
            var candidate = baseName;
            var counter = 1;
            while (await _userManager.FindByNameAsync(candidate) != null)
                candidate = $"{baseName}{counter++}";
            return candidate;
        }
    }
}
