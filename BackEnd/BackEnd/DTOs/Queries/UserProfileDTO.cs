namespace BackEnd.DTOs.Queries
{
    /// <summary>
    /// Data Transfer Object representing the user's profile information.
    /// Combines user attributes with active company cash flow summary settings.
    /// </summary>
    public class UserProfileDTO
    {
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public string CompanyName { get; set; } = string.Empty;
        public bool HasCompany { get; set; }
        public decimal CashBalance { get; set; }
        public decimal CashThreshold { get; set; }
    }
}
