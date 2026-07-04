namespace BackEnd.DTOs.Queries
{
    /// <summary>
    /// Response DTO for a support ticket — used in admin listing endpoints.
    /// </summary>
    public class SupportTicketResponseDTO
    {
        public int Id { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public bool RequestAdminPrivileges { get; set; }
        public string Status { get; set; } = "Open";
        public string? AdminResponse { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
