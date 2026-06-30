using BackEnd.Context;
using BackEnd.Models;

namespace BackEnd.Repositories
{
    /// <summary>
    /// EF Core implementation of <see cref="IUnitOfWork"/>. Wraps the DI-scoped
    /// <see cref="FinSightContext"/> and lazily creates repositories that all share that single
    /// context instance, so everything staged through them participates in one transaction.
    /// </summary>
    public class UnitOfWork : IUnitOfWork
    {
        private readonly FinSightContext _context;

        private IForecastRepository? _forecasts;
        private IAlertRepository? _alerts;
        private IGenericRepository<Company>? _companies;
        private IGenericRepository<Transaction>? _transactions;
        private IGenericRepository<InvoiceBill>? _invoiceBills;

        public UnitOfWork(FinSightContext context)
        {
            _context = context;
        }

        public IForecastRepository Forecasts
            => _forecasts ??= new ForecastRepository(_context);

        public IAlertRepository Alerts
            => _alerts ??= new AlertRepository(_context);

        public IGenericRepository<Company> Companies
            => _companies ??= new GenericRepository<Company>(_context);

        public IGenericRepository<Transaction> Transactions
            => _transactions ??= new GenericRepository<Transaction>(_context);

        public IGenericRepository<InvoiceBill> InvoiceBills
            => _invoiceBills ??= new GenericRepository<InvoiceBill>(_context);

        public async Task<int> SaveChangesAsync()
            => await _context.SaveChangesAsync();

        public async Task ExecuteTransactionAsync(Func<Task> operation)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                await operation();
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public void Dispose()
        {
            _context.Dispose();
            GC.SuppressFinalize(this);
        }
    }
}
