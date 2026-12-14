using System.Data.Common;
using System.Linq.Expressions;
using Lantern.Repository;
using Lantern.Repository.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Lantern.Api.Tests.Infrastructure;

internal sealed class SqlProbe(string connectionString)
{
    private readonly CommandCounter counter = new();

    public int Commands => counter.Count;

    public LanternContext Context() => new(new DbContextOptionsBuilder<LanternContext>().UseSqlServer(connectionString).AddInterceptors(counter).Options);

    public async Task<List<TEntity>> RowsAsync<TEntity>(Expression<Func<TEntity, bool>> where)
        where TEntity : class
    {
        await using var context = Context();

        return await context.Set<TEntity>().AsNoTracking().Where(where).ToListAsync();
    }

    public async Task<List<string>> StringsOfAsync<TEntity>()
        where TEntity : class =>
        [
            .. (await RowsAsync<TEntity>(_ => true))
                .SelectMany(row => typeof(TEntity).GetProperties().Select(property => property.GetValue(row)))
                .OfType<string>(),
        ];

    public async Task AddChildAsync(Guid familyId, Guid childId, int classLevel)
    {
        await using var context = Context();
        if (await context.Set<FamilyEntity>().FindAsync(familyId) is null)
        {
            context.Add(new FamilyEntity { FamilyId = familyId, Region = "Gujarat", Board = "Cbse", RecoveryWrappedKey = "key", RecoverySalt = "salt", CreatedAt = DateTimeOffset.UtcNow });
            await context.SaveChangesAsync();
        }

        context.Add(
            new ChildEntity
            {
                FamilyId = familyId,
                ChildId = childId,
                Name = "locked:name",
                School = "locked:school",
                BirthYear = "locked:2016",
                ClassLevel = classLevel,
                Position = await context.Set<ChildEntity>().CountAsync(row => row.FamilyId == familyId) + 100,
                Status = "Active",
                CreatedAt = DateTimeOffset.UtcNow,
            }
        );
        await context.SaveChangesAsync();
    }

    public async Task<int> ProgressRowsAsync(Guid childId) =>
        (await RowsAsync<PlanProgressEntity>(row => row.ChildId == childId)).Count
        + (await RowsAsync<AttemptProgressEntity>(row => row.ChildId == childId)).Count
        + (await RowsAsync<ConceptProgressEntity>(row => row.ChildId == childId)).Count
        + (await RowsAsync<CheckAnswerEntity>(row => row.ChildId == childId)).Count;

    public async Task<int> ExecuteAsync(FormattableString sql)
    {
        await using var context = Context();

        return await context.Database.ExecuteSqlAsync(sql);
    }

    private sealed class CommandCounter : DbCommandInterceptor
    {
        private int count;

        public int Count => count;

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default
        )
        {
            Interlocked.Increment(ref count);

            return ValueTask.FromResult(result);
        }
    }
}
