using System.Threading.Tasks;
using BackEnd.DTOs.Commands;

namespace BackEnd.Services
{
    public interface IInvoiceService
    {
        Task<int> UploadInvoicesAsync(UploadInvoicesCommand command, string username);
    }
}
