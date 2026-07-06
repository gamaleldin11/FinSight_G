using BackEnd.Context;
using BackEnd.Models;
using Microsoft.EntityFrameworkCore;

namespace BackEnd.Repositories
{
    /// <summary>
    /// EF Core implementation of <see cref="IForecastRepository"/>.
    /// </summary>
    public class ForecastRepository : GenericRepository<Forecast>, IForecastRepository
    {
        public ForecastRepository(FinSightContext context) : base(context)
        {
        }

        public async Task<Forecast?> GetLatestForCompanyAsync(int companyId)
            => await _dbSet
                .Where(f => f.CompanyId == companyId && !f.IsDeleted)
                .OrderByDescending(f => f.ForecastDate)
                .FirstOrDefaultAsync();
    }
}
