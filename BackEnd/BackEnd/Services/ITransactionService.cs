using BackEnd.DTOs.Commands;
using BackEnd.Models;

namespace BackEnd.Services
{
    public interface ITransactionService
    {
        Task<int> UploadTransactionsAsync(UploadTransactionsCommand command, string username);
        Task<List<Transaction>> GetTransactionsByCompanyAsync(int companyId);
        Task<bool> UpdateTransactionAsync(int id, UpdateTransactionDto dto, string userName);
        Task<bool> DeleteTransactionAsync(int id, string userName);
    }
}
