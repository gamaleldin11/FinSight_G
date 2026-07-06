using System.Threading.Tasks;

namespace BackEnd.Services
{
    public interface ILLMService
    {
        Task<string> GenerateInsightAsync(string prompt);
    }
}
