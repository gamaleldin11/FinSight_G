using MediatR;
//using Microsoft.AspNetCore.Http;

namespace BackEnd.DTOs.Commands
{
    public class UploadTransactionsCommand : IRequest<int>
    {
        public IFormFile File { get; set; }
        public int CompanyId { get; set; }
    }
}
