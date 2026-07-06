using Microsoft.AspNetCore.Http;

namespace BackEnd.DTOs.Commands
{
    public class UploadInvoicesCommand
    {
        public IFormFile File { get; set; } = null!;
        public int CompanyId { get; set; }
    }
}
