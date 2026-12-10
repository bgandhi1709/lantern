using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore.Query;

namespace Lantern.Repository.UnitOfWork;

internal interface IUnitOfWork<TEntity>
    where TEntity : class
{
    IQueryable<TEntity> EmptyQueryable { get; }

    IQueryable<TEntity> Locked(FormattableString sql);

    Task AddAsync(TEntity entity, CancellationToken cancellationToken);

    Task AddAsync(IReadOnlyCollection<TEntity> entities, CancellationToken cancellationToken);

    Task<bool> TryAddAsync(TEntity entity, CancellationToken cancellationToken);

    Task UpdateAsync(TEntity entity, CancellationToken cancellationToken);

    Task<int> UpdateAsync(IQueryable<TEntity> rows, Action<UpdateSettersBuilder<TEntity>> setters, CancellationToken cancellationToken);

    Task<bool> LockAsync<TProperty>(IQueryable<TEntity> rows, Expression<Func<TEntity, TProperty>> anyNonKeyColumn, CancellationToken cancellationToken);

    Task<int> RemoveAsync(IQueryable<TEntity> rows, CancellationToken cancellationToken);

    Task TransactionAsync(Func<Task> work, CancellationToken cancellationToken);
}
