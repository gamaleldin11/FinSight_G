using System.Linq.Expressions;
using BackEnd.Context;
using Microsoft.EntityFrameworkCore;

namespace BackEnd.Repositories
{
    /// <summary>
    /// EF Core implementation of <see cref="IGenericRepository{T}"/>.
    /// One reusable class serves every aggregate (OCP). It operates on the
    /// <see cref="FinSightContext"/> supplied by the Unit of Work, so every repository
    /// created within the same unit shares one <see cref="DbContext"/> / transaction.
    /// </summary>
    public class GenericRepository<T> : IGenericRepository<T> where T : class
    {
        protected readonly FinSightContext _context;
        protected readonly DbSet<T> _dbSet;

        public GenericRepository(FinSightContext context)
        {
            _context = context;
            _dbSet = context.Set<T>();
        }

        public virtual async Task<T?> GetByIdAsync(int id)
            => await _dbSet.FindAsync(id);

        public virtual async Task<IReadOnlyList<T>> GetAllAsync()
            => await _dbSet.ToListAsync();

        public virtual async Task<IReadOnlyList<T>> FindAsync(Expression<Func<T, bool>> predicate)
            => await _dbSet.Where(predicate).ToListAsync();

        public virtual async Task AddAsync(T entity)
            => await _dbSet.AddAsync(entity);

        public virtual async Task AddRangeAsync(IEnumerable<T> entities)
            => await _dbSet.AddRangeAsync(entities);

        public virtual void Update(T entity)
            => _dbSet.Update(entity);

        public virtual void Remove(T entity)
            => _dbSet.Remove(entity);
    }
}
