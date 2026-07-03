namespace BackEnd.DTOs.Queries
{
    public class CompanyListDto
    {
        public int CompanyId { get; set; }

        public string Name { get; set; } = string.Empty;

        public string Industry { get; set; } = string.Empty;

        public int EmployeeCount { get; set; }

        public string Description { get; set; } = string.Empty;

        public decimal CashBalance { get; set; }

        public decimal CashThreshold { get; set; }

        public int UsersCount { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}