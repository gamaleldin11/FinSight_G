using Microsoft.AspNetCore.SignalR;
using System.Threading.Tasks;

namespace BackEnd.Hubs
{
    public interface IFinSightClient
    {
        Task ReceiveForecastUpdate(int forecastId, int companyId);
        Task ReceiveAlertUpdate(int companyId);
        Task ReceiveUserUpdate();
        Task ReceiveTicketUpdate();
        Task ForceProfileReload(string email);
    }

    public class FinSightHub : Hub<IFinSightClient>
    {
    }
}
