using BackEnd.DTOs.Queries;
using BackEnd.Services; // Ensure to have access to ForecastRequest
using System.Threading.Tasks;

namespace BackEnd.Services
{
    /// <summary>
    /// Service to aggregate historical and expected cash flows to be sent to the forecasting service.
    /// </summary>
    public interface ICashFlowAggregationService
    {
        Task<ForecastRequest> AggregateCashFlowAsync(GetForecastInputQuery query);
    }
}
