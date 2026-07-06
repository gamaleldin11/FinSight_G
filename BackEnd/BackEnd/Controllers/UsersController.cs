using BackEnd.DTOs.Commands;
using BackEnd.DTOs.Queries;
using BackEnd.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.SignalR;
using BackEnd.Hubs;

namespace BackEnd.Controllers
{
    [ApiController]
    [Route("api/users")]
    [Authorize(Roles = "Admin")]
    public class UsersController : ControllerBase
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IHubContext<FinSightHub, IFinSightClient> _hubContext;

        public UsersController(
            UserManager<ApplicationUser> userManager,
            IHubContext<FinSightHub, IFinSightClient> hubContext)
        {
            _userManager = userManager;
            _hubContext = hubContext;
        }

        // =====================================
        // GET ALL USERS (PAGINATED)
        // =====================================
        [HttpGet]
        public async Task<IActionResult> GetUsers(int page = 1, int pageSize = 10)
        {
            if (page < 1)
                page = 1;

            if (pageSize < 1 || pageSize > 100)
                pageSize = 10;

            var query = _userManager.Users
                .Include(u => u.Company)
                .Where(u => !u.IsDeleted)
                .AsNoTracking();

            var totalCount = await query.CountAsync();

            var users = await query
                .OrderBy(u => u.FullName)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var items = new List<UserListDto>();

            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user);

                items.Add(new UserListDto
                {
                    Id = user.Id,
                    FullName = user.FullName,
                    UserName = user.UserName ?? "",
                    Email = user.Email ?? "",
                    Role = roles.FirstOrDefault() ?? "",
                    CompanyId = user.CompanyId,
                    Company = user.Company?.Name ?? "N/A"
                });
            }

            return Ok(new PaginatedResponse<UserListDto>
            {
                Data = items,
                TotalRecords = totalCount,
                PageNumber = page,
                PageSize = pageSize,
                TotalPages = (int)Math.Ceiling((double)totalCount / pageSize)
            });
        }

        // =====================================
        // GET USER BY ID
        // =====================================
        [HttpGet("{id}")]
        public async Task<IActionResult> GetUser(string id)
        {
            var user = await _userManager.Users
                .Include(u => u.Company)
                .FirstOrDefaultAsync(u => u.Id == id && !u.IsDeleted);

            if (user == null)
                return NotFound();

            var roles = await _userManager.GetRolesAsync(user);

            return Ok(new UserListDto
            {
                Id = user.Id,
                FullName = user.FullName,
                UserName = user.UserName ?? "",
                Email = user.Email ?? "",
                Role = roles.FirstOrDefault() ?? "",
                CompanyId = user.CompanyId,
                Company = user.Company?.Name ?? "N/A"
            });
        }

        // =====================================
        // CREATE USER
        // =====================================
        [HttpPost]
        public async Task<IActionResult> Create(CreateUserDto dto)
        {
            var user = new ApplicationUser
            {
                UserName = dto.UserName,
                FullName = dto.FullName,
                Email = dto.Email,
                CompanyId = dto.CompanyId,
                CreatedAt = DateTime.UtcNow,
                IsDeleted = false
            };

            var result = await _userManager.CreateAsync(user, dto.Password);

            if (!result.Succeeded)
                return BadRequest(result.Errors);

            if (!string.IsNullOrWhiteSpace(dto.Role))
            {
                var roleResult = await _userManager.AddToRoleAsync(user, dto.Role);

                if (!roleResult.Succeeded)
                    return BadRequest(roleResult.Errors);
            }

            await _hubContext.Clients.All.ReceiveUserUpdate();

            return Ok(new UserListDto
            {
                Id = user.Id,
                FullName = user.FullName,
                UserName = user.UserName ?? "",
                Email = user.Email ?? "",
                Role = dto.Role,
                CompanyId = user.CompanyId,
                Company = ""
            });
        }

        // =====================================
        // UPDATE USER
        // =====================================
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(string id, CreateUserDto dto)
        {
            var user = await _userManager.Users
                .FirstOrDefaultAsync(u => u.Id == id && !u.IsDeleted);

            if (user == null)
                return NotFound();

            user.FullName = dto.FullName;
            user.UserName = dto.UserName;
            user.Email = dto.Email;
            user.CompanyId = dto.CompanyId;
            user.ModifiedAt = DateTime.UtcNow;

            var updateResult = await _userManager.UpdateAsync(user);

            if (!updateResult.Succeeded)
                return BadRequest(updateResult.Errors);

            var currentRoles = await _userManager.GetRolesAsync(user);

            if (currentRoles.Any())
            {
                var removeResult = await _userManager.RemoveFromRolesAsync(user, currentRoles);

                if (!removeResult.Succeeded)
                    return BadRequest(removeResult.Errors);
            }

            if (!string.IsNullOrWhiteSpace(dto.Role))
            {
                var addRoleResult = await _userManager.AddToRoleAsync(user, dto.Role);

                if (!addRoleResult.Succeeded)
                    return BadRequest(addRoleResult.Errors);
            }

            var roles = await _userManager.GetRolesAsync(user);

            await _hubContext.Clients.All.ReceiveUserUpdate();

            return Ok(new UserListDto
            {
                Id = user.Id,
                FullName = user.FullName,
                UserName = user.UserName ?? "",
                Email = user.Email ?? "",
                Role = roles.FirstOrDefault() ?? "",
                CompanyId = user.CompanyId,
                Company = ""
            });
        }

        // =====================================
        // SOFT DELETE USER
        // =====================================
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(string id)
        {
            var user = await _userManager.Users
                .FirstOrDefaultAsync(u => u.Id == id);

            if (user == null)
                return NotFound();

            user.IsDeleted = true;
            user.DeletedAt = DateTime.UtcNow;

            var result = await _userManager.UpdateAsync(user);

            if (!result.Succeeded)
                return BadRequest(result.Errors);

            await _hubContext.Clients.All.ReceiveUserUpdate();

            return Ok();
        }
    }
}