using System.Threading.Tasks;
using BackEnd.Models;

namespace BackEnd.Services
{
    public interface ILangFlowOrchestratorClient
    {
        Task TriggerCfoAnalysisAsync(int forecastId, Company company, decimal cash30, decimal cash60, decimal cash90, RiskLevel riskLevel);
        Task<string> AskRagChatAsync(string question, string sessionId);
    }
}