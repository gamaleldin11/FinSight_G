using BackEnd.DTOs.Commands;

namespace BackEnd.Services
{
    public interface ITransactionService
    {
        Task<int> UploadTransactionsAsync(UploadTransactionsCommand command, string username);
    }
}
