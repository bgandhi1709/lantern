using Lantern.Api.Tests.Infrastructure;
using Lantern.Repository.Entities;
using Lantern.Repository.UnitOfWork;

namespace Lantern.Api.Tests.Repository;

[Collection(ApiCollection.Name)]
public sealed class UnitOfWorkTests(SqlFixture sql)
{
    [Fact]
    public async Task LockAsync_OutsideATransaction_IsRefused()
    {
        await using var context = new SqlProbe(sql.ConnectionString).Context();
        var families = new UnitOfWork<FamilyEntity>(context);

        await Assert.ThrowsAsync<InvalidOperationException>(() => families.LockAsync(families.EmptyQueryable, family => family.CreatedAt, CancellationToken.None));
    }

    [Fact]
    public async Task LockAsync_NoMatchingRow_SaysSo()
    {
        await using var context = new SqlProbe(sql.ConnectionString).Context();
        var families = new UnitOfWork<FamilyEntity>(context);
        var missing = Guid.NewGuid();
        var locked = true;

        await families.TransactionAsync(
            async () => locked = await families.LockAsync(families.EmptyQueryable.Where(family => family.FamilyId == missing), family => family.CreatedAt, CancellationToken.None),
            CancellationToken.None
        );

        Assert.False(locked);
    }
}
