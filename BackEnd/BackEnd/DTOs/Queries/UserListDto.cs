namespace BackEnd.DTOs.Queries
{
    public class UserListDto
    {
        public string Id { get; set; } = string.Empty;

        public string FullName { get; set; } = string.Empty;

        public string UserName { get; set; }

        public string Email { get; set; } = string.Empty;

        public string Role { get; set; } = string.Empty;

        public int? CompanyId { get; set; }

        public string Company { get; set; } = string.Empty;
    }
}