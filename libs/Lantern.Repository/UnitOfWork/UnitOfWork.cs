using System.Linq.Expressions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;

namespace Lantern.Repository.UnitOfWork;

internal sealed class UnitOfWork<TEntity>(LanternContext context) : IUnitOfWork<TEntity>
    where TEntity : class
{
    private const int DuplicateKey = 2627;

    private const int DuplicateIndexKey = 2601;

    public IQueryable<TEntity> EmptyQueryable => context.Set<TEntity>().AsNoTracking();

    public IQueryable<TEntity> Locked(FormattableString sql) => context.Set<TEntity>().FromSql(sql).AsNoTracking();

    public async Task AddAsync(TEntity entity, CancellationToken cancellationToken) => await AddAsync([entity], cancellationToken);

    public async Task AddAsync(IReadOnlyCollection<TEntity> entities, CancellationToken cancellationToken)
    {
        try
        {
            context.Set<TEntity>().AddRange(entities);
            await context.SaveChangesAsync(cancellationToken);
        }
        finally
        {
            context.ChangeTracker.Clear();
        }
    }

    public async Task<bool> TryAddAsync(TEntity entity, CancellationToken cancellationToken)
    {
        try
        {
            await AddAsync(entity, cancellationToken);

            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: DuplicateKey or DuplicateIndexKey })
        {
            return false;
        }
    }

    public async Task UpdateAsync(TEntity entity, CancellationToken cancellationToken)
    {
        try
        {
            context.Set<TEntity>().Update(entity);
            await context.SaveChangesAsync(cancellationToken);
        }
        finally
        {
            context.ChangeTracker.Clear();
        }
    }

    public Task<int> UpdateAsync(IQueryable<TEntity> rows, Action<UpdateSettersBuilder<TEntity>> setters, CancellationToken cancellationToken) =>
        rows.ExecuteUpdateAsync(setters, cancellationToken);

    public async Task<bool> LockAsync<TProperty>(
        IQueryable<TEntity> rows,
        Expression<Func<TEntity, TProperty>> anyNonKeyColumn,
        CancellationToken cancellationToken
    ) =>
        context.Database.CurrentTransaction is null
            ? throw new InvalidOperationException("A row lock lasts only as long as a transaction; call LockAsync inside TransactionAsync.")
            : await rows.ExecuteUpdateAsync(row => row.SetProperty(anyNonKeyColumn, anyNonKeyColumn), cancellationToken) > 0;

    public Task<int> RemoveAsync(IQueryable<TEntity> rows, CancellationToken cancellationToken) => rows.ExecuteDeleteAsync(cancellationToken);

    public async Task TransactionAsync(Func<Task> work, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(work);

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        await work();
        await transaction.CommitAsync(cancellationToken);
    }
}
