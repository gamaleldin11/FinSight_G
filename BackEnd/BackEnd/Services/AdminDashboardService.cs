using BackEnd.Context;
using BackEnd.Models;
using FinSight.API.DTOs.Admin;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BackEnd.Services
{
    public class AdminDashboardService : IAdminDashboardService
    {
        private readonly FinSightContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public AdminDashboardService(
            FinSightContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<AdminDashboardDto> GetDashboardAsync()
        {
            //---------------------------------------------------------
            // Users
            //---------------------------------------------------------
            var users = await _context.Users
                .Where(u => !u.IsDeleted)
                .Include(u => u.Company)
                .OrderByDescending(u => u.CreatedAt)
                .ToListAsync();

            int admins = 0;
            int owners = 0;
            int accountants = 0;

            var recentUsers = new List<RecentUserDto>();

            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user);

                var role = roles.FirstOrDefault() ?? "";

                if (role == "Admin")
                    admins++;

                else if (role == "Owner" || role == "SME Owner")
                    owners++;

                else if (role == "Accountant")
                    accountants++;

                if (recentUsers.Count < 5)
                {
                    recentUsers.Add(new RecentUserDto
                    {
                        Id = user.Id,
                        Name = user.FullName,
                        Email = user.Email ?? "",
                        Role = role,
                        Company = user.Company?.Name ?? "N/A"
                    });
                }
            }

            //---------------------------------------------------------
            // Companies
            //---------------------------------------------------------

            var companies = await _context.Companies
                .Where(c => !c.IsDeleted)
                .Include(c => c.Users)
                .OrderByDescending(c => c.CreatedAt)
                .Take(5)
                .ToListAsync();

            var recentCompanies = companies.Select(c => new RecentCompanyDto
            {
                Id = c.CompanyId,
                Name = c.Name,
                UsersCount = c.Users.Count,
                CreatedAt = c.CreatedAt
            }).ToList();

            //---------------------------------------------------------
            // Revenue / Expenses
            //---------------------------------------------------------

            var transactions = await _context.DailyAggregatedTransactions
                //.Where(t => !t.IsDeleted)
                .ToListAsync();

            decimal totalRevenue = transactions
                //.Where(t => t.TotalRevenue > 0)
                .Sum(t => t.TotalRevenue);

            decimal totalExpenses = transactions
                //.Where(t => t.Amount < 0)
                .Sum(t => Math.Abs(t.TotalExpense));

            foreach (var t in transactions)
            {
                Console.WriteLine($"{t.Date}  Revenue={t.TotalRevenue}");
            }

            //---------------------------------------------------------
            // Revenue chart
            //---------------------------------------------------------

            var chart = new List<RevenueExpenseDto>();

            for (int i = 29; i >= 0; i--)
            {
                var date = DateTime.Today.AddDays(-i);

                var dayTransactions = transactions
                    .Where(t => t.Date == date.Date);

                chart.Add(new RevenueExpenseDto
                {
                    Day = date.ToString("MMM dd"),

                    Revenue = dayTransactions
                        //.Where(t => t.Amount > 0)
                        .Sum(t => t.TotalRevenue),

                    Expense = dayTransactions
                        //.Where(t => t.Amount < 0)
                        .Sum(t => Math.Abs(t.TotalExpense))
                });
            }

            //---------------------------------------------------------
            // DTO
            //---------------------------------------------------------

            return new AdminDashboardDto
            {
                TotalCompanies = await _context.Companies.CountAsync(c => !c.IsDeleted),

                TotalUsers = users.Count,

                TotalRevenue = totalRevenue,

                TotalExpenses = totalExpenses,

                Admins = admins,

                Owners = owners,

                Accountants = accountants,

                RevenueExpense = chart,

                RecentCompanies = recentCompanies,

                RecentUsers = recentUsers
            };
        }
    }
}