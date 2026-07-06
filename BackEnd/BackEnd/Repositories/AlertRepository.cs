using BackEnd.Context;
using BackEnd.Models;

namespace BackEnd.Repositories
{
    /// <summary>
    /// EF Core implementation of <see cref="IAlertRepository"/>.
    /// Owns the canonical construction of low-cash danger alerts (KAN-177): the severity,
    /// message and suggested-action wording live here only, unifying what used to be inlined
    /// at each call site.
    /// </summary>
    public class AlertRepository : GenericRepository<Alert>, IAlertRepository
    {
        public AlertRepository(FinSightContext context) : base(context)
        {
        }

        public async Task AddDangerAlertAsync(int companyId, RiskLevel riskLevel, decimal cashThreshold, string createdBy)
        {
            var isHigh = riskLevel == RiskLevel.High;

            var alert = new Alert
            {
                CompanyId = companyId,
                AlertType = AlertType.LowCash,
                Severity = isHigh ? AlertSeverity.Critical : AlertSeverity.Warning,
                Message = $"Cash reserves are forecasted to drop below your safety threshold of EGP {cashThreshold:N0} within the next 90 days.",
                SuggestedAction = isHigh
                    ? "Action Required: Defer non-essential AP payments immediately and run collections campaigns on outstanding receivables."
                    : "Proactive Warning: Monitor upcoming invoice dates and optimize variable expenses.",
                IsRead = false,
                CreatedBy = createdBy,
                CreatedAt = DateTime.UtcNow,
                IsDeleted = false
            };

            await _dbSet.AddAsync(alert);
        }
    }
}
