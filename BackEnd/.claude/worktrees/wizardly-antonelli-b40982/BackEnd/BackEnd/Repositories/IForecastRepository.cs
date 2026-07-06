using BackEnd.Models;

namespace BackEnd.Repositories
{
    /// <summary>
    /// Forecast-specific repository (KAN-175). Extends the generic contract so forecast
    /// inserts go through the shared abstraction and are committed transactionally by the
    /// Unit of Work. Forecast-specific queries can be added here without touching other types.
    /// </summary>
    public interface IForecastRepository : IGenericRepository<Forecast>
    {
        /// <summary>
        /// Returns the most recent forecast for a company, or null if none exists.
        /// </summary>
        Task<Forecast?> GetLatestForCompanyAsync(int companyId);
    }
}
