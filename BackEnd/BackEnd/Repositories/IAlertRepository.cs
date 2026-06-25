using BackEnd.Models;

namespace BackEnd.Repositories
{
    /// <summary>
    /// Alert-specific repository (KAN-177). Extends the generic contract with the single
    /// canonical entry point for writing "danger" (low-cash) alerts, so every caller that
    /// raises a danger alert does so through one unified, consistent code path.
    /// </summary>
    public interface IAlertRepository : IGenericRepository<Alert>
    {
        /// <summary>
        /// Stages a standardized low-cash danger alert for the given company.
        /// Severity, message and suggested action are derived from <paramref name="riskLevel"/>
        /// in one place so the wording can never drift between callers.
        /// The change is persisted when the owning Unit of Work saves/commits.
        /// </summary>
        Task AddDangerAlertAsync(int companyId, RiskLevel riskLevel, decimal cashThreshold, string createdBy);
    }
}
