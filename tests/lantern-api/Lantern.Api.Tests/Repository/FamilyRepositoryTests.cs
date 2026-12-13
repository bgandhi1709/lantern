using Lantern.Api.Tests.Infrastructure;
using Lantern.Core.Constants;
using Lantern.Core.Exceptions;
using Lantern.Core.Models;
using Lantern.Repository.Entities;
using Microsoft.Data.SqlClient;

namespace Lantern.Api.Tests.Repository;

[Collection(ApiCollection.Name)]
public sealed class FamilyRepositoryTests(SqlFixture sql) : IDisposable
{
    private readonly RepositoryHarness harness = new(sql.ConnectionString);

    [Fact]
    public async Task RegisterAsync_ThenRead_ReturnsParentFamilyAndChildrenInOrder()
    {
        var uid = NewUid();
        var family = NewFamily();
        var first = NewChild(family, 0, "Aarav");
        var second = NewChild(family, 1, "Diya");

        await harness.FamilyRepository().RegisterAsync(uid, family, NewParent(family), [second, first], CancellationToken.None);

        var parent = await harness.FamilyRepository().FindParentAsync(uid, CancellationToken.None);
        var stored = await harness.FamilyRepository().SingleAsync(family.FamilyId, family.FamilyId, CancellationToken.None);
        var children = await harness.ChildRepository().CollectionAsync(family.FamilyId, CancellationToken.None);

        Assert.Equal(("locked:Meena", "locked:meena@example.test", family.FamilyId), (parent!.Name, parent.Email, parent.FamilyId));
        Assert.Equal(("Gujarat", BoardType.Ssc), (stored.Region, stored.Board));
        Assert.Equal(("recovery-key", "recovery-salt"), (stored.RecoveryWrappedKey, stored.RecoverySalt));
        Assert.Equal(["Aarav", "Diya"], children.Select(child => child.Name));
    }

    [Fact]
    public async Task RegisterAsync_TenAtOnce_ExactlyOneWinsAndLosersLeaveNoFamilyBehind()
    {
        var uid = NewUid();
        var candidates = Enumerable.Range(0, 10).Select(_ => NewFamily()).ToList();

        var attempts = candidates
            .Select(async family =>
            {
                try
                {
                    await harness.FamilyRepository().RegisterAsync(uid, family, NewParent(family), [NewChild(family, 0)], CancellationToken.None);
                    return true;
                }
                catch (LanternException ex) when (ex.Code == LanternErrorCode.AlreadyRegistered)
                {
                    return false;
                }
            });

        Assert.Equal(1, (await Task.WhenAll(attempts)).Count(won => won));
        var ids = candidates.Select(family => family.FamilyId).ToList();
        Assert.Single(await harness.Sql.RowsAsync<FamilyEntity>(row => ids.Contains(row.FamilyId)));
        Assert.Single(await harness.Sql.RowsAsync<ChildEntity>(row => ids.Contains(row.FamilyId)));
    }

    [Fact]
    public async Task RegisterAsync_WritesOneParentAndEachChild_UnderTheFamily()
    {
        var uid = NewUid();
        var family = NewFamily();
        await harness.FamilyRepository().RegisterAsync(uid, family, NewParent(family), [NewChild(family, 0), NewChild(family, 1)], CancellationToken.None);

        Assert.Single(await harness.Sql.RowsAsync<ParentEntity>(row => row.FamilyId == family.FamilyId));
        Assert.Equal(2, (await harness.Sql.RowsAsync<ChildEntity>(row => row.FamilyId == family.FamilyId)).Count);
    }

    [Fact]
    public async Task RegisterAsync_StoresTheLockedValuesAndKeysAsSent_AndNoUid()
    {
        var uid = NewUid();
        var family = NewFamily();
        var parent = NewParent(family);
        var child = NewChild(family, 0, "Aarav");
        await harness.FamilyRepository().RegisterAsync(uid, family, parent, [child], CancellationToken.None);

        List<object> rows =
        [
            .. await harness.Sql.RowsAsync<FamilyEntity>(row => row.FamilyId == family.FamilyId),
            .. await harness.Sql.RowsAsync<ParentEntity>(row => row.FamilyId == family.FamilyId),
            .. await harness.Sql.RowsAsync<ChildEntity>(row => row.FamilyId == family.FamilyId),
        ];
        var values = rows.SelectMany(row => row.GetType().GetProperties().Select(property => property.GetValue(row))).OfType<string>().ToList();

        foreach (var sent in new[] { parent.Name, parent.Email, child.Name, child.BirthYear, family.RecoveryWrappedKey })
        {
            Assert.Contains(sent, values);
        }

        Assert.DoesNotContain(values, value => value.Contains(uid, StringComparison.Ordinal));
        Assert.Equal("Ssc", rows.OfType<FamilyEntity>().Single().Board);
    }

    [Fact]
    public async Task RegisterAsync_WhenTheFamilyIdIsTaken_Throws_AndLeavesTheFirstFamilyAlone()
    {
        var family = NewFamily();
        await harness.FamilyRepository().RegisterAsync(NewUid(), family, NewParent(family), [NewChild(family, 0, "Aarav")], CancellationToken.None);
        var intruderUid = NewUid();
        var intruder = NewFamily();
        intruder.FamilyId = family.FamilyId;
        intruder.RecoveryWrappedKey = "intruder-key";

        await Errors.ThrowsAsync(LanternErrorCode.FamilyIdTaken, () =>
            harness.FamilyRepository().RegisterAsync(intruderUid, intruder, NewParent(intruder), [NewChild(intruder, 0, "Intruder")], CancellationToken.None)
        );

        Assert.Null(await harness.FamilyRepository().FindParentAsync(intruderUid, CancellationToken.None));
        var stored = await harness.FamilyRepository().SingleAsync(family.FamilyId, family.FamilyId, CancellationToken.None);
        Assert.Equal("recovery-key", stored.RecoveryWrappedKey);
        Assert.Equal(["Aarav"], (await harness.ChildRepository().CollectionAsync(family.FamilyId, CancellationToken.None)).Select(child => child.Name));
    }

    [Fact]
    public async Task RegisterAsync_WhenAlreadyRegistered_ThrowsAndWritesNothing()
    {
        var uid = NewUid();
        var family = NewFamily();
        await harness.FamilyRepository().RegisterAsync(uid, family, NewParent(family), [NewChild(family, 0)], CancellationToken.None);
        var again = NewFamily();

        await Errors.ThrowsAsync(LanternErrorCode.AlreadyRegistered, () =>
            harness.FamilyRepository().RegisterAsync(uid, again, NewParent(again), [NewChild(again, 0)], CancellationToken.None)
        );

        Assert.Equal(family.FamilyId, (await harness.FamilyRepository().FindParentAsync(uid, CancellationToken.None))!.FamilyId);
        Assert.Empty(await harness.Sql.RowsAsync<FamilyEntity>(row => row.FamilyId == again.FamilyId));
    }

    [Fact]
    public async Task FindParentAsync_Unknown_ReturnsNull() =>
        Assert.Null(await harness.FamilyRepository().FindParentAsync(NewUid(), CancellationToken.None));

    [Fact]
    public async Task RegisterAsync_StoresTimesAsUtc()
    {
        var uid = NewUid();
        var family = NewFamily();
        var parent = NewParent(family);
        parent.ConsentAt = new DateTimeOffset(2026, 9, 25, 12, 0, 0, TimeSpan.FromHours(5.5));
        await harness.FamilyRepository().RegisterAsync(uid, family, parent, [NewChild(family, 0)], CancellationToken.None);

        var stored = await harness.FamilyRepository().FindParentAsync(uid, CancellationToken.None);

        Assert.Equal(parent.ConsentAt, stored!.ConsentAt);
        Assert.Equal(TimeSpan.Zero, stored.ConsentAt.Offset);
    }

    [Fact]
    public async Task AMissingSchema_FailsLoudly_AndNeverReadsAsNotRegistered()
    {
        using var empty = new RepositoryHarness(sql.EmptyDatabase());
        var family = NewFamily();

        await Assert.ThrowsAsync<SqlException>(() => empty.FamilyRepository().FindParentAsync(NewUid(), CancellationToken.None));
        await Assert.ThrowsAsync<SqlException>(() =>
            empty.FamilyRepository().RegisterAsync(NewUid(), family, NewParent(family), [NewChild(family, 0)], CancellationToken.None)
        );
    }

    [Fact]
    public async Task AQueryWithoutAFamilyId_IsRefused()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => harness.FamilyRepository().SingleOrNullAsync(Guid.Empty, Guid.NewGuid(), CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentException>(() => harness.FamilyRepository().RemoveParentsAsync(Guid.Empty, CancellationToken.None));
    }

    [Fact]
    public async Task AnotherFamilysRow_IsExactlyAsMissingAsAnUnknownId()
    {
        var (_, family) = await RegisteredAsync();
        var (_, other) = await RegisteredAsync();

        Assert.Null(await harness.FamilyRepository().SingleOrNullAsync(other.FamilyId, family.FamilyId, CancellationToken.None));
        Assert.Null(await harness.FamilyRepository().SingleOrNullAsync(other.FamilyId, Guid.NewGuid(), CancellationToken.None));
    }

    [Fact]
    public async Task RemoveParentsAsync_RemovesTheFamilysProfiles_AndKeepsItsRowsAndOtherFamilies()
    {
        var (uid, family) = await RegisteredAsync();
        var (otherUid, _) = await RegisteredAsync();

        await harness.FamilyRepository().RemoveParentsAsync(family.FamilyId, CancellationToken.None);

        Assert.Null(await harness.FamilyRepository().FindParentAsync(uid, CancellationToken.None));
        Assert.NotNull(await harness.FamilyRepository().FindParentAsync(otherUid, CancellationToken.None));
        Assert.NotEmpty(await RowsOfAsync(family));
    }

    [Fact]
    public async Task EraseAsync_RemovesEveryRowOfTheFamily_IsSafeToRepeat_AndKeepsOtherFamilies()
    {
        var (uid, family) = await RegisteredAsync();
        var (otherUid, other) = await RegisteredAsync();

        await harness.FamilyRepository().EraseAsync(family.FamilyId, CancellationToken.None);
        await harness.FamilyRepository().EraseAsync(family.FamilyId, CancellationToken.None);

        Assert.Empty(await RowsOfAsync(family));
        Assert.Empty(await harness.Sql.RowsAsync<ParentEntity>(row => row.FamilyId == family.FamilyId));
        Assert.Null(await harness.FamilyRepository().FindParentAsync(uid, CancellationToken.None));
        Assert.NotEmpty(await RowsOfAsync(other));
        Assert.NotNull(await harness.FamilyRepository().FindParentAsync(otherUid, CancellationToken.None));
    }

    [Fact]
    public async Task EraseAsync_LeavesAProfileThatNowBelongsToAnotherFamily()
    {
        var (uid, family) = await RegisteredAsync();
        await harness.FamilyRepository().RemoveParentsAsync(family.FamilyId, CancellationToken.None);
        var again = NewFamily();
        await harness.FamilyRepository().RegisterAsync(uid, again, NewParent(again), [NewChild(again, 0)], CancellationToken.None);

        await harness.FamilyRepository().EraseAsync(family.FamilyId, CancellationToken.None);

        Assert.Equal(again.FamilyId, (await harness.FamilyRepository().FindParentAsync(uid, CancellationToken.None))!.FamilyId);
    }

    private async Task<(string Uid, Family Family)> RegisteredAsync()
    {
        var uid = NewUid();
        var family = NewFamily();
        await harness.FamilyRepository().RegisterAsync(uid, family, NewParent(family), [NewChild(family, 0)], CancellationToken.None);

        return (uid, family);
    }

    private async Task<List<object>> RowsOfAsync(Family family) =>
        [
            .. await harness.Sql.RowsAsync<FamilyEntity>(row => row.FamilyId == family.FamilyId),
            .. await harness.Sql.RowsAsync<ChildEntity>(row => row.FamilyId == family.FamilyId),
        ];

    private static string NewUid() => $"uid-{Guid.NewGuid():N}";

    internal static Family NewFamily() =>
        new()
        {
            FamilyId = Guid.NewGuid(),
            Region = "Gujarat",
            Board = BoardType.Ssc,
            RecoveryWrappedKey = "recovery-key",
            RecoverySalt = "recovery-salt",
            CreatedAt = DateTimeOffset.UtcNow,
        };

    internal static Parent NewParent(Family family) =>
        new()
        {
            ParentId = Guid.NewGuid(),
            FamilyId = family.FamilyId,
            Name = "locked:Meena",
            Email = "locked:meena@example.test",
            Language = "gu",
            ConsentVersion = "2026-09",
            ConsentAt = DateTimeOffset.UtcNow,
            CreatedAt = DateTimeOffset.UtcNow,
        };

    internal static Child NewChild(Family family, int position, string name = "Kavya") =>
        new()
        {
            FamilyId = family.FamilyId,
            ChildId = Guid.NewGuid(),
            Name = name,
            School = "locked:School",
            ClassLevel = 1,
            BirthYear = "locked:2020",
            Position = position,
            CreatedAt = DateTimeOffset.UtcNow,
            Status = ChildStatus.Active,
        };

    public void Dispose() => harness.Dispose();
}
