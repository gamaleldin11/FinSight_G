using System.Linq.Expressions;

namespace BackEnd.Repositories
{
    /// <summary>
    /// Generic data-access abstraction over a single entity type.
    /// Services depend on this interface (DIP) instead of <see cref="Context.FinSightContext"/>.
    /// Adding a new aggregate requires no new code (OCP) — it reuses this contract.
    /// Note: write methods only stage changes; persistence is committed by the owning Unit of Work.
    /// </summary>
    public interface IGenericRepository<T> where T : class
    {
        Task<T?> GetByIdAsync(int id);

        Task<IReadOnlyList<T>> GetAllAsync();

        Task<IReadOnlyList<T>> FindAsync(Expression<Func<T, bool>> predicate);

        Task AddAsync(T entity);

        Task AddRangeAsync(IEnumerable<T> entities);

        void Update(T entity);

        void Remove(T entity);
    }
}
