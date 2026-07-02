using FinSight.API.DTOs.Admin;

namespace BackEnd.Services
{
    public interface IAdminDashboardService
    {
        Task<AdminDashboardDto> GetDashboardAsync();
    }
}
