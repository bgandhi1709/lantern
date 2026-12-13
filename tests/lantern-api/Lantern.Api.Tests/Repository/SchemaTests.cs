using Lantern.Api.Tests.Infrastructure;
using Lantern.Core.Models;
using Lantern.Migrator;
using Lantern.Repository.Entities;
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
        var chapter = new ChapterRef(family.FamilyId, child.ChildId, 1, "chapter-1");
        await harness.ProgressRepository().StartAttemptAsync(chapter, Guid.NewGuid(), 2, "v1", DateTimeOffset.UtcNow, CancellationToken.None);
        await harness.ProgressRepository().MarkConceptDoneAsync(chapter, "c1", DateTimeOffset.UtcNow, CancellationToken.None);
        await harness.ProgressRepository().RecordCheckAsync(chapter, Guid.NewGuid(), DateTimeOffset.UtcNow, [new CheckedConcept { ConceptId = "c1", Title = "One", Right = true }], "v1", CancellationToken.None);

        await harness.Sql.ExecuteAsync($"DELETE FROM family WHERE family_id = {family.FamilyId}");

        Assert.Empty(await harness.Sql.RowsAsync<ParentEntity>(_ => true));
        Assert.Empty(await harness.Sql.RowsAsync<ChildEntity>(_ => true));
        Assert.Empty(await harness.Sql.RowsAsync<ChapterAttemptEntity>(_ => true));
        Assert.Empty(await harness.Sql.RowsAsync<ConceptDoneEntity>(_ => true));
        Assert.Empty(await harness.Sql.RowsAsync<ChapterCheckEntity>(_ => true));
        Assert.Empty(await harness.Sql.RowsAsync<ChapterProgressEntity>(_ => true));
    }

    public void Dispose() => harness.Dispose();
}
