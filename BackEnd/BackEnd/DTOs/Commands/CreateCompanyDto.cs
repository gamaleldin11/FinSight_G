namespace BackEnd.DTOs.Commands
{
    public class CreateCompanyDto
    {
        public string Name { get; set; }
        public string Industry { get; set; }
        public int EmployeeCount { get; set; }
        public string Description { get; set; }
        public decimal CashBalance { get; set; }
        public decimal CashThreshold { get; set; }
    }
}
