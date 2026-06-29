using System.Threading.Tasks;

namespace BackEnd.Services
{
    public interface IChatService
    {
        Task<string> AskAsync(int companyId, string userId, string sessionId, string question);
    }
}