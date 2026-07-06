namespace FinSight.API.DTOs.Admin
{
    public class AdminDashboardDto
    {
        public int TotalCompanies { get; set; }

        public int TotalUsers { get; set; }

        public decimal TotalRevenue { get; set; }

        public decimal TotalExpenses { get; set; }

        public int Admins { get; set; }

        public int Owners { get; set; }

        public int Accountants { get; set; }

        public List<RevenueExpenseDto> RevenueExpense { get; set; } = new();

        public List<RecentCompanyDto> RecentCompanies { get; set; } = new();

        public List<RecentUserDto> RecentUsers { get; set; } = new();
    }

    public class RevenueExpenseDto
    {
        public string Day { get; set; } = "";

        public decimal Revenue { get; set; }

        public decimal Expense { get; set; }
    }

    public class RecentCompanyDto
    {
        public int Id { get; set; }

        public string Name { get; set; } = "";

        public int UsersCount { get; set; }

        public DateTime CreatedAt { get; set; }
    }

    public class RecentUserDto
    {
        public string Id { get; set; } = "";

        public string Name { get; set; } = "";

        public string Email { get; set; } = "";

        public string Role { get; set; } = "";

        public string? Company { get; set; }
    }
}