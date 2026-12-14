using Lantern.Api.Tests.Infrastructure;
using Lantern.Core.Constants;
using Lantern.Functions.Tests.Infrastructure;

namespace Lantern.Functions.Tests;

[Collection(FunctionsCollection.Name)]
public sealed class ProgressSweepTests(AzuriteFixture azurite, SqlFixture sql) : IDisposable
{
    private const int RowsPerChapter = 4;
    private static readonly DateTimeOffset Day = new(2026, 10, 1, 16, 5, 40, TimeSpan.Zero);

    private readonly FunctionsHost host = new(azurite.ConnectionString, sql.ConnectionString);

    [Fact]
    public async Task DeletingAChild_RemovesItsProgressInEveryChapter_AndNothingOfItsSiblingOrAnotherFamily()
    {
        using var caller = host.Caller(NewUid());
        using var neighbour = host.Caller(NewUid());
        var family = await caller.RegisterAsync(BoardType.Cbse, 7, 7);
        var other = await neighbour.RegisterAsync(BoardType.Cbse, 7);
        var (leaving, staying) = (family.Children[0].ChildId, family.Children[1].ChildId);
        await WorkedOnAsync(leaving, "gegp101");
        await WorkedOnAsync(leaving, "gepr101");
        await WorkedOnAsync(staying, "gegp101");
        await WorkedOnAsync(other.Children[0].ChildId, "gegp101");

        await caller.Children.RemoveAsync(leaving, CancellationToken.None);
        await host.DeliverAsync();

        Assert.Equal(0, await ProgressRowsAsync(leaving));
        Assert.Equal(RowsPerChapter, await ProgressRowsAsync(staying));
        Assert.Equal(RowsPerChapter, await ProgressRowsAsync(other.Children[0].ChildId));
    }

    [Fact]
    public async Task DeletingAFamily_RemovesTheProgressOfEveryChild_AndNothingOfAnotherFamily()
    {
        using var caller = host.Caller(NewUid());
        using var neighbour = host.Caller(NewUid());
        var family = await caller.RegisterAsync(BoardType.Cbse, 7, 7);
        var other = await neighbour.RegisterAsync(BoardType.Cbse, 7);
        foreach (var child in family.Children)
        {
            await WorkedOnAsync(child.ChildId, "gegp101");
        }

        await WorkedOnAsync(other.Children[0].ChildId, "gegp101");

        await caller.EraseFamilyAsync();
        await host.DeliverAsync();

        foreach (var child in family.Children)
        {
            Assert.Equal(0, await ProgressRowsAsync(child.ChildId));
        }

        Assert.Equal(RowsPerChapter, await ProgressRowsAsync(other.Children[0].ChildId));
    }

    [Fact]
    public async Task DeletingAChild_TwiceOver_StillLeavesNothing()
    {
        using var caller = host.Caller(NewUid());
        var family = await caller.RegisterAsync(BoardType.Cbse, 7);
        var child = family.Children[0].ChildId;
        await WorkedOnAsync(child, "gegp101");
        await caller.Children.RemoveAsync(child, CancellationToken.None);
        await host.DeliverAsync();

        await host.Services.DeliverAsync(host.Sender.Sent[^1]);

        Assert.Equal(0, await ProgressRowsAsync(child));
    }

    public void Dispose() => host.Dispose();

    private SqlProbe Sql => new(sql.ConnectionString);

    private async Task WorkedOnAsync(Guid childId, string chapterId)
    {
        var seed = new ProgressSeed(Sql);
        await seed.StartAsync(childId, chapterId, Day);
        await seed.CheckAsync(childId, chapterId, Day, ("c1", true));
    }

    private Task<int> ProgressRowsAsync(Guid childId) => Sql.ProgressRowsAsync(childId);

    private static string NewUid() => $"uid-{Guid.NewGuid():N}";
}
