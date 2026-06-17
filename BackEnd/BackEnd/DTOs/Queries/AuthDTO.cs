namespace BackEnd.DTOs.Queries
{
    public class AuthDTO
    {
        public string token { get; set; }
        public DateTime expiresAt { get; set; }
    }
}
