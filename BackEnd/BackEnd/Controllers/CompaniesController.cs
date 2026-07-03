using BackEnd.Context;
using BackEnd.DTOs.Commands;
using BackEnd.DTOs.Queries;
using BackEnd.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BackEnd.Controllers
{
    [ApiController]
    [Route("api/companies")]
    [Authorize(Roles = "Admin")]
    public class CompaniesController : ControllerBase
    {
        private readonly FinSightContext _context;

        public CompaniesController(FinSightContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll(int page = 1, int pageSize = 10)
        {
            if (page < 1)
                page = 1;

            if (pageSize < 1)
                pageSize = 10;

            var query = _context.Companies
                .Where(c => !c.IsDeleted);

            var totalCount = await query.CountAsync();

            var companies = await query
                .OrderByDescending(c => c.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(c => new CompanyListDto
                {
                    CompanyId = c.CompanyId,
                    Name = c.Name,
                    Industry = c.Industry,
                    EmployeeCount = c.EmployeeCount,
                    Description = c.Description,
                    CashBalance = c.CashBalance,
                    CashThreshold = c.CashThreshold,
                    UsersCount = c.Users.Count,
                    CreatedAt = c.CreatedAt
                })
                .ToListAsync();

            return Ok(new PagedResult<CompanyListDto>
            {
                Items = companies,
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize
            });
        }

        /*
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var companies = await _context.Companies
                .Where(c => !c.IsDeleted)
                .Select(c => new CompanyListDto
                {
                    CompanyId = c.CompanyId,
                    Name = c.Name,
                    Industry = c.Industry,
                    EmployeeCount = c.EmployeeCount,
                    Description = c.Description,
                    CashBalance = c.CashBalance,
                    CashThreshold = c.CashThreshold,
                    UsersCount = c.Users.Count,
                    CreatedAt = c.CreatedAt
                })
                .ToListAsync();

            return Ok(companies);
        }
        */

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var company = await _context.Companies
                .Where(c => c.CompanyId == id && !c.IsDeleted)
                .Select(c => new CompanyListDto
                {
                    CompanyId = c.CompanyId,
                    Name = c.Name,
                    Industry = c.Industry,
                    EmployeeCount = c.EmployeeCount,
                    Description = c.Description,
                    CashBalance = c.CashBalance,
                    CashThreshold = c.CashThreshold,
                    UsersCount = c.Users.Count,
                    CreatedAt = c.CreatedAt
                })
                .FirstOrDefaultAsync();

            if (company == null)
                return NotFound();

            return Ok(company);
        }

        [HttpPost]
        public async Task<IActionResult> Create(CreateCompanyDto dto)
        {
            var company = new Company
            {
                Name = dto.Name,
                Industry = dto.Industry,
                EmployeeCount = dto.EmployeeCount,
                Description = dto.Description,
                CashBalance = dto.CashBalance,
                CashThreshold = dto.CashThreshold,
                CreatedAt = DateTime.UtcNow,
                IsDeleted = false
            };

            _context.Companies.Add(company);
            await _context.SaveChangesAsync();

            return Ok(new CompanyListDto
            {
                CompanyId = company.CompanyId,
                Name = company.Name,
                Industry = company.Industry,
                EmployeeCount = company.EmployeeCount,
                Description = company.Description,
                CashBalance = company.CashBalance,
                CashThreshold = company.CashThreshold,
                UsersCount = 0,
                CreatedAt = company.CreatedAt
            });
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, CreateCompanyDto dto)
        {
            var company = await _context.Companies.FindAsync(id);

            if (company == null || company.IsDeleted)
                return NotFound();

            company.Name = dto.Name;
            company.Industry = dto.Industry;
            company.EmployeeCount = dto.EmployeeCount;
            company.Description = dto.Description;
            company.CashBalance = dto.CashBalance;
            company.CashThreshold = dto.CashThreshold;
            company.ModifiedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return Ok(company);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var company = await _context.Companies.FindAsync(id);

            if (company == null)
                return NotFound();

            company.IsDeleted = true;
            company.DeletedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return Ok();
        }
    }
}