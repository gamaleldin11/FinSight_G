namespace BackEnd.DTOs.Commands
{
    public class AlertResponseDto
    {
        public int Id { get; set; }
        public string Message { get; set; } = string.Empty;
        public string Severity { get; set; } = string.Empty;
        public string? Recommendation { get; set; }
        public bool IsRead { get; set; }
        public DateTime CreatedAt { get; set; }
        public string DetectedAgo { get; set; } = string.Empty;
    }
}
