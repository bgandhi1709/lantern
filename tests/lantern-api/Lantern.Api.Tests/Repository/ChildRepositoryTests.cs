using Lantern.Api.Tests.Infrastructure;
using Lantern.Core.Constants;
using Lantern.Core.Exceptions;
using Lantern.Core.Models;
using static Lantern.Api.Tests.Repository.FamilyRepositoryTests;

namespace Lantern.Api.Tests.Repository;

[Collection(ApiCollection.Name)]
public sealed class ChildRepositoryTests(SqlFixture sql) : IDisposable
{
    private readonly RepositoryHarness harness = new(sql.ConnectionString);

    [Fact]
    public async Task AddAsync_TenAtOnceAtFive_ExactlyOneWins()
    {
        var family = await RegisteredAsync(5);

        var attempts = Enumerable
            .Range(0, 10)
            .Select(async _ =>
            {
                try
                {
                    await harness.ChildRepository().AddAsync(NewChild(family, 0), CancellationToken.None);
                    return true;
                }
                catch (LanternException ex) when (ex.Code == LanternErrorCode.ChildLimitReached)
                {
                    return false;
                }
            });

        Assert.Equal(1, (await Task.WhenAll(attempts)).Count(won => won));
        Assert.Equal(6, (await harness.ChildRepository().CollectionAsync(family.FamilyId, CancellationToken.None)).Count);
    }

    [Fact]
    public async Task AddAsync_AtSix_ThrowsChildLimitReached()
    {
        var family = await RegisteredAsync(6);

        await Errors.ThrowsAsync(LanternErrorCode.ChildLimitReached, () =>
            harness.ChildRepository().AddAsync(NewChild(family, 0), CancellationToken.None)
        );
    }

    [Fact]
    public async Task AddOrGetAsync_SetsThePositionAfterTheOthers_AndARepeatReturnsTheStoredChild()
    {
        var family = await RegisteredAsync(2);
        var added = NewChild(family, 0, "Kavya");

        var (first, created) = await harness.ChildRepository().AddOrGetAsync(added, CancellationToken.None);
        var repeat = NewChild(family, 0, "Someone else");
        repeat.ChildId = added.ChildId;
        var (again, createdAgain) = await harness.ChildRepository().AddOrGetAsync(repeat, CancellationToken.None);

        Assert.Equal((2, true), (first.Position, created));
        Assert.Equal(("Kavya", 2, false), (again.Name, again.Position, createdAgain));
        Assert.Equal(3, (await harness.ChildRepository().CollectionAsync(family.FamilyId, CancellationToken.None)).Count);
    }

    [Fact]
    public async Task AddOrGetAsync_TheSameIdTenTimesAtOnce_AddsOneChild_AndEveryCallGetsIt()
    {
        var family = await RegisteredAsync(2);
        var childId = Guid.NewGuid();

        var results = await Task.WhenAll(
            Enumerable
                .Range(0, 10)
                .Select(_ =>
                {
                    var child = NewChild(family, 0, "Kavya");
                    child.ChildId = childId;
                    return harness.ChildRepository().AddOrGetAsync(child, CancellationToken.None);
                })
        );

        Assert.Equal(1, results.Count(result => result.Created));
        Assert.All(results, result => Assert.Equal(childId, result.Child.ChildId));
        Assert.Equal(3, (await harness.ChildRepository().CollectionAsync(family.FamilyId, CancellationToken.None)).Count);
    }

    [Fact]
    public async Task AddOrGetAsync_AChildBeingDeleted_IsRefused()
    {
        var family = await RegisteredAsync(2);
        var added = NewChild(family, 0);
        await harness.ChildRepository().AddAsync(added, CancellationToken.None);
        await harness.ChildRepository().MarkDeletingAsync(family.FamilyId, added.ChildId, CancellationToken.None);

        await Errors.ThrowsAsync(LanternErrorCode.ChildDeleting, () => harness.ChildRepository().AddOrGetAsync(added, CancellationToken.None));
    }

    [Fact]
    public async Task UpdateAsync_ChangesFields_KeepsClassAndStatus()
    {
        var family = NewFamily();
        var child = NewChild(family, 0);
        child.School = "Green School";
        child.ClassLevel = 6;
        await harness.FamilyRepository().RegisterAsync(NewUid(), family, NewParent(family), [child], CancellationToken.None);

        await harness.ChildRepository().UpdateAsync(
            new Child { FamilyId = family.FamilyId, ChildId = child.ChildId, Name = "New Name", School = "New School", BirthYear = "2019", ClassLevel = 9 },
            CancellationToken.None
        );

        var stored = Assert.Single(await harness.ChildRepository().CollectionAsync(family.FamilyId, CancellationToken.None));
        Assert.Equal(("New Name", "New School", "2019", 6, ChildStatus.Active), (stored.Name, stored.School, stored.BirthYear, stored.ClassLevel, stored.Status));
    }

    [Fact]
    public async Task UpdateAsync_MissingOrDeleting_ThrowsNotFound()
    {
        var family = NewFamily();
        var child = NewChild(family, 0);
        await harness.FamilyRepository().RegisterAsync(NewUid(), family, NewParent(family), [child], CancellationToken.None);

        await Errors.ThrowsAsync(LanternErrorCode.ChildNotFound, () =>
            harness.ChildRepository().UpdateAsync(NewChild(family, 0), CancellationToken.None)
        );

        await harness.ChildRepository().MarkDeletingAsync(family.FamilyId, child.ChildId, CancellationToken.None);
        await Errors.ThrowsAsync(LanternErrorCode.ChildNotFound, () => harness.ChildRepository().UpdateAsync(child, CancellationToken.None));
    }

    [Fact]
    public async Task MarkDeletingAsync_SetsTheStatus_KeepsTheRestOfTheRow_AndIsRepeatable()
    {
        var family = NewFamily();
        var child = NewChild(family, 0, "Aarav");
        await harness.FamilyRepository().RegisterAsync(NewUid(), family, NewParent(family), [child], CancellationToken.None);

        await harness.ChildRepository().MarkDeletingAsync(family.FamilyId, child.ChildId, CancellationToken.None);
        await harness.ChildRepository().MarkDeletingAsync(family.FamilyId, child.ChildId, CancellationToken.None);

        var stored = await harness.ChildRepository().SingleAsync(family.FamilyId, child.ChildId, CancellationToken.None);
        Assert.Equal((ChildStatus.Deleting, "Aarav"), (stored.Status, stored.Name));
    }

    [Fact]
    public async Task MarkDeletingAsync_ForARowThatIsGone_IsNotAnError()
    {
        await harness.ChildRepository().MarkDeletingAsync(Guid.NewGuid(), Guid.NewGuid(), CancellationToken.None);
    }

    [Fact]
    public async Task RemoveAsync_RemovesOnlyThatRow_AndIsRepeatable()
    {
        var family = NewFamily();
        var gone = NewChild(family, 0);
        var sibling = NewChild(family, 1);
        await harness.FamilyRepository().RegisterAsync(NewUid(), family, NewParent(family), [gone, sibling], CancellationToken.None);

        await harness.ChildRepository().RemoveAsync(family.FamilyId, gone.ChildId, CancellationToken.None);
        await harness.ChildRepository().RemoveAsync(family.FamilyId, gone.ChildId, CancellationToken.None);

        Assert.Equal(
            [sibling.ChildId],
            (await harness.ChildRepository().CollectionAsync(family.FamilyId, CancellationToken.None)).Select(child => child.ChildId)
        );
        Assert.NotNull(await harness.FamilyRepository().SingleOrNullAsync(family.FamilyId, family.FamilyId, CancellationToken.None));
    }

    [Fact]
    public async Task RemoveAsync_TakesTheChildsProgressWithIt_AndLeavesTheSiblings()
    {
        var family = NewFamily();
        var gone = NewChild(family, 0);
        var sibling = NewChild(family, 1);
        await harness.FamilyRepository().RegisterAsync(NewUid(), family, NewParent(family), [gone, sibling], CancellationToken.None);
        var seed = new ProgressSeed(harness.Sql);
        foreach (var child in new[] { gone, sibling })
        {
            await seed.StartAsync(child.ChildId, "chapter-1", DateTimeOffset.UtcNow);
            await seed.TaughtAsync(child.ChildId, "chapter-1", DateTimeOffset.UtcNow, "c1");
        }

        await harness.ChildRepository().RemoveAsync(family.FamilyId, gone.ChildId, CancellationToken.None);

        Assert.Equal(0, await harness.Sql.ProgressRowsAsync(gone.ChildId));
        Assert.Equal(3, await harness.Sql.ProgressRowsAsync(sibling.ChildId));
    }

    [Fact]
    public async Task AddOrGetAsync_AnIdAnotherFamilysChildHas_IsRefused_AndTheirChildStaysTheirs()
    {
        var mine = await RegisteredAsync(1);
        var theirs = await RegisteredAsync(1);
        var taken = (await harness.ChildRepository().CollectionAsync(theirs.FamilyId, CancellationToken.None)).Single();
        var added = NewChild(mine, 0);
        added.ChildId = taken.ChildId;

        await Errors.ThrowsAsync(LanternErrorCode.ChildIdTaken, () => harness.ChildRepository().AddOrGetAsync(added, CancellationToken.None));

        Assert.Single(await harness.ChildRepository().CollectionAsync(theirs.FamilyId, CancellationToken.None));
        Assert.Single(await harness.ChildRepository().CollectionAsync(mine.FamilyId, CancellationToken.None));
    }

    [Fact]
    public async Task SingleAsync_ChildOfAnotherFamily_IsNotFound()
    {
        var mine = await RegisteredAsync(1);
        var theirs = NewFamily();
        var theirChild = NewChild(theirs, 0);
        await harness.FamilyRepository().RegisterAsync(NewUid(), theirs, NewParent(theirs), [theirChild], CancellationToken.None);

        await Errors.ThrowsAsync(LanternErrorCode.ChildNotFound, () =>
            harness.ChildRepository().SingleAsync(mine.FamilyId, theirChild.ChildId, CancellationToken.None)
        );
    }

    private async Task<Family> RegisteredAsync(int children)
    {
        var family = NewFamily();
        await harness.FamilyRepository().RegisterAsync(
            NewUid(),
            family,
            NewParent(family),
            [.. Enumerable.Range(0, children).Select(position => NewChild(family, position))],
            CancellationToken.None
        );

        return family;
    }

    private static string NewUid() => $"uid-{Guid.NewGuid():N}";

    public void Dispose() => harness.Dispose();
}
