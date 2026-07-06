namespace BackEnd.DTOs.Queries
{
    /// <summary>An accountant assigned to the Owner's company.</summary>
    public class AccountantDto
    {
        public string Id { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
    }
}
