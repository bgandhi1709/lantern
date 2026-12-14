using Lantern.Api.Tests.Infrastructure;
using DbUp;
using Lantern.Migrator;
using Lantern.Repository.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using static Lantern.Api.Tests.Repository.FamilyRepositoryTests;

namespace Lantern.Api.Tests.Repository;

[Collection(ApiCollection.Name)]
public sealed class SchemaTests(SqlFixture sql) : IDisposable
{
    private readonly RepositoryHarness harness = new(sql.CreateDatabase());

    [Fact]
    public void ApplyingTheMigrationsAgain_ChangesNothing()
    {
        var connectionString = sql.CreateDatabase();

        SchemaMigrator.Apply(connectionString);
        SchemaMigrator.Apply(connectionString);
    }

    [Fact]
    public async Task DeletingAFamilyRow_RemovesEveryRowBeneathItInOneStatement()
    {
        var family = NewFamily();
        var child = NewChild(family, 0);
        await harness.FamilyRepository().RegisterAsync($"uid-{Guid.NewGuid():N}", family, NewParent(family), [child], CancellationToken.None);
        var seed = new ProgressSeed(harness.Sql);
        await seed.StartAsync(child.ChildId, "chapter-1", DateTimeOffset.UtcNow);
        await seed.CheckAsync(child.ChildId, "chapter-1", DateTimeOffset.UtcNow, ("c1", true));

        await harness.Sql.ExecuteAsync($"DELETE FROM Family WHERE FamilyId = {family.FamilyId}");

        Assert.Empty(await harness.Sql.RowsAsync<ParentEntity>(_ => true));
        Assert.Empty(await harness.Sql.RowsAsync<ChildEntity>(_ => true));
        Assert.Equal(0, await harness.Sql.ProgressRowsAsync(child.ChildId));
        Assert.Single(await harness.Sql.RowsAsync<PlanEntity>(_ => true));
    }

    [Fact]
    public async Task TheRenameScript_KeepsEveryRow()
    {
        var connectionString = sql.EmptyDatabase();
        DeployFirstScriptOnly(connectionString);
        var (familyId, childId) = (Guid.NewGuid(), Guid.NewGuid());
        var probe = new SqlProbe(connectionString);
        await probe.ExecuteAsync($"INSERT INTO family VALUES ({familyId}, 'Gujarat', 'Cbse', 'key', 'salt', SYSDATETIMEOFFSET())");
        await probe.ExecuteAsync(
            $"INSERT INTO parent VALUES ({Guid.NewGuid()}, {familyId}, 'hash', 'locked:name', 'locked:email', 'gu', '2026-09', SYSDATETIMEOFFSET(), SYSDATETIMEOFFSET())"
        );
        await probe.ExecuteAsync(
            $"INSERT INTO child VALUES ({familyId}, {childId}, 'locked:child', 'locked:school', 'locked:year', 6, 0, 'Active', SYSDATETIMEOFFSET())"
        );

        await probe.ExecuteAsync($"INSERT INTO action_ledger VALUES ('RemoveFamily', 'id-1', 'payload', NULL, SYSDATETIMEOFFSET(), SYSDATETIMEOFFSET(), NULL)");
        await probe.ExecuteAsync($"INSERT INTO action_done VALUES ('RemoveFamily', 'id-1', 'remove-family')");

        SchemaMigrator.Apply(connectionString);

        Assert.Equal("payload", Assert.Single(await probe.RowsAsync<ActionEntity>(_ => true)).Payload);
        Assert.Equal("remove-family", Assert.Single(await probe.RowsAsync<ActionDoneEntity>(_ => true)).Subscriber);
        Assert.Equal("Gujarat", Assert.Single(await probe.RowsAsync<FamilyEntity>(_ => true)).Region);
        Assert.Equal("locked:email", Assert.Single(await probe.RowsAsync<ParentEntity>(_ => true)).Email);
        var child = Assert.Single(await probe.RowsAsync<ChildEntity>(_ => true));
        Assert.Equal((childId, "locked:year", 6), (child.ChildId, child.BirthYear, child.ClassLevel));
    }

    [Fact]
    public async Task TheSchema_HasNoViews_AndEveryNameIsPascalCase()
    {
        var names = await StringsAsync(
            """
            SELECT name FROM sys.tables WHERE name <> 'SchemaVersions'
            UNION ALL SELECT c.name FROM sys.columns c JOIN sys.tables t ON t.object_id = c.object_id WHERE t.name <> 'SchemaVersions'
            """
        );
        var constraints = await StringsAsync(
            """
            SELECT o.name FROM sys.objects o JOIN sys.tables t ON t.object_id = o.parent_object_id WHERE t.name <> 'SchemaVersions'
            UNION ALL SELECT i.name FROM sys.indexes i JOIN sys.tables t ON t.object_id = i.object_id WHERE i.name IS NOT NULL AND t.name <> 'SchemaVersions'
            """
        );

        Assert.Empty(await StringsAsync("SELECT name FROM sys.views"));
        Assert.All(names, name => Assert.Matches("^[A-Z][A-Za-z0-9]*$", name));
        Assert.All(constraints, name => Assert.Matches("^(PK|FK|UQ|CK|IX)(_[A-Z][A-Za-z0-9]*)+$", name));
    }

    [Fact]
    public async Task TheProgressIndexes_Exist_WithTheirFilters()
    {
        var indexes = await StringsAsync(
            """
            SELECT name + ' ' + ISNULL(filter_definition, '') FROM sys.indexes
            WHERE name IN ('IX_Plan_ChapterId', 'IX_PlanProgress_Open', 'IX_ConceptProgress_Taught')
            """
        );

        Assert.Equal(
            ["IX_ConceptProgress_Taught ([TaughtAt] IS NOT NULL)", "IX_PlanProgress_Open ([ClosedAt] IS NULL)", "IX_Plan_ChapterId "],
            indexes.Order(StringComparer.Ordinal)
        );
    }

    [Theory]
    [InlineData("2026-12-14", null)]
    [InlineData(null, "Done")]
    [InlineData("2026-12-14", "Passed")]
    public async Task APlansClosedTimeAndReason_AreSetTogether_AndTheReasonIsKnown(string closedAt, string closedAs)
    {
        var childId = await StartedChildAsync();

        await Assert.ThrowsAsync<SqlException>(() => harness.Sql.ExecuteAsync($"UPDATE PlanProgress SET ClosedAt = {closedAt}, ClosedAs = {closedAs} WHERE ChildId = {childId}"));
    }

    [Fact]
    public async Task AnAnswer_ForAConceptNotOpenedInTheAttempt_IsRefused()
    {
        var childId = await StartedChildAsync();

        await Assert.ThrowsAsync<SqlException>(() => harness.Sql.ExecuteAsync($"INSERT INTO CheckAnswer VALUES ({childId}, 'plan:chapter-1', 1, 'c1', 1, 1)"));
    }

    private async Task<Guid> StartedChildAsync()
    {
        var childId = Guid.NewGuid();
        await harness.Sql.AddChildAsync(Guid.NewGuid(), childId, 6);
        await new ProgressSeed(harness.Sql).StartAsync(childId, "chapter-1", DateTimeOffset.UtcNow);

        return childId;
    }

    private async Task<List<string>> StringsAsync(string sql)
    {
        await using var context = harness.Sql.Context();

        return await context.Database.SqlQueryRaw<string>(sql).ToListAsync();
    }

    private static void DeployFirstScriptOnly(string connectionString)
    {
        var result = DeployChanges.To.SqlDatabase(connectionString)
            .WithScriptsEmbeddedInAssembly(typeof(SchemaMigrator).Assembly, name => name.EndsWith("0001_schema.sql", StringComparison.Ordinal))
            .LogToNowhere()
            .Build()
            .PerformUpgrade();

        Assert.True(result.Successful, result.Error?.ToString());
    }

    public void Dispose() => harness.Dispose();
}
