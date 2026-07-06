using BackEnd.Models;

namespace BackEnd.Repositories
{
    /// <summary>
    /// Unit of Work (KAN-172). Coordinates a single <see cref="Context.FinSightContext"/>
    /// across all repositories so related writes are persisted together, and exposes explicit
    /// transaction control. Its only responsibility is coordination of save/transaction (SRP);
    /// entity-specific behavior lives in the repositories it exposes.
    /// </summary>
    public interface IUnitOfWork : IDisposable
    {
        IForecastRepository Forecasts { get; }

        IAlertRepository Alerts { get; }

        IGenericRepository<Company> Companies { get; }

        IGenericRepository<Transaction> Transactions { get; }

        IGenericRepository<InvoiceBill> InvoiceBills { get; }

        /// <summary>Persists all staged changes in one batch.</summary>
        Task<int> SaveChangesAsync();

        /// <summary>
        /// Runs <paramref name="operation"/> inside a database transaction: the operation stages
        /// changes, then they are saved and committed atomically. Any exception rolls everything
        /// back, leaving no partial writes.
        /// </summary>
        Task ExecuteTransactionAsync(Func<Task> operation);
    }
}
