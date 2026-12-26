using Lantern.Api.Tests.Infrastructure;
using Lantern.Repository;

namespace Lantern.Api.Tests.Storage;

[Collection(ApiCollection.Name)]
public sealed class PlanProgressRepositoryTests(SqlFixture sql) : IAsyncLifetime, IDisposable
{
    private static readonly DateTimeOffset Day = new(2026, 10, 20, 17, 0, 0, TimeSpan.Zero);
    private static readonly string[] NumberPlay = ["gegp103"];

    private readonly Guid familyId = Guid.NewGuid();
    private readonly Guid childId = Guid.NewGuid();
    private readonly RepositoryHarness harness = new(sql.ConnectionString);

    private PlanProgressRepository Repository => harness.PlanProgressRepository();

    private ProgressSeed Seed => new(harness.Sql);

    public async ValueTask InitializeAsync() => await harness.Sql.AddChildAsync(familyId, childId, 6);

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task AttemptsAsync_AChapterNeverStarted_ReturnsNothing() =>
        Assert.Empty(await Repository.AttemptsAsync(familyId, childId, NumberPlay, CancellationToken.None));

    [Fact]
    public async Task AttemptsAsync_TwoAttempts_ComeOldestFirst_EachWithItsCheckedCountAndAnswers()
    {
        await Seed.StartAsync(childId, "gegp103", Day);
        await Seed.OpenedAsync(childId, "gegp103", Day, "c1", "c2");
        await Seed.CheckAsync(childId, "gegp103", Day.AddDays(1), ("c2", false), ("c1", true), ("c1", false));
        await Seed.StartAsync(childId, "gegp103", Day.AddDays(2));
        await Seed.OpenedAsync(childId, "gegp103", Day.AddDays(2), "c1");

        var attempts = await Repository.AttemptsAsync(familyId, childId, NumberPlay, CancellationToken.None);

        Assert.Equal([(1, 2, (DateTimeOffset?)Day.AddDays(1)), (2, 0, null)], attempts.Select(a => (a.AttemptNumber, a.ConceptsChecked, a.CheckedAt)));
        Assert.Equal([("c1", 1, true), ("c1", 2, false), ("c2", 1, false)], attempts[0].Answers.Select(a => (a.ConceptId, a.QuestionNumber, a.IsRight)));
        Assert.Empty(attempts[1].Answers);
        Assert.Equal(("gegp103", "plan:gegp103", Day), (attempts[0].ChapterId, attempts[0].PlanId, attempts[0].StartedAt));
    }

    [Fact]
    public async Task AttemptSummariesAsync_CountsEachAttemptsCheckedConcepts_InOneQuery_WithoutReadingAnswers()
    {
        await Seed.StartAsync(childId, "gegp103", Day);
        await Seed.CheckAsync(childId, "gegp103", Day.AddDays(1), ("c2", false), ("c1", true), ("c1", false));
        await Seed.StartAsync(childId, "gegp103", Day.AddDays(2));
        var before = harness.Sql.Commands;

        var attempts = await Repository.AttemptSummariesAsync(familyId, childId, NumberPlay, CancellationToken.None);

        Assert.Equal(1, harness.Sql.Commands - before);
        Assert.Equal([(1, 2, true), (2, 0, true)], attempts.Select(a => (a.AttemptNumber, a.ConceptsChecked, a.Answers.Count == 0)));
    }

    [Fact]
    public async Task AttemptsAsync_IsOneSqlQuery_HoweverMuchHistoryThereIs()
    {
        await Seed.StartAsync(childId, "gegp103", Day);
        await Seed.CheckAsync(childId, "gegp103", Day, ("c1", true), ("c2", false));
        await Seed.StartAsync(childId, "gegp103", Day.AddDays(1));
        var before = harness.Sql.Commands;

        await Repository.AttemptsAsync(familyId, childId, NumberPlay, CancellationToken.None);

        Assert.Equal(1, harness.Sql.Commands - before);
    }

    [Fact]
    public async Task AttemptsAsync_ASecondPlanOfAChapter_ComesAfterTheFirst()
    {
        await Seed.StartAsync(childId, "gegp103", Day, "z-first");
        await Seed.StartAsync(childId, "gegp103", Day.AddDays(1), "a-second");

        var attempts = await Repository.AttemptsAsync(familyId, childId, NumberPlay, CancellationToken.None);

        Assert.Equal(["z-first", "a-second"], attempts.Select(attempt => attempt.PlanId));
    }

    [Fact]
    public async Task AttemptsAsync_ReadsOnlyTheAskedChapters_OfThatChild()
    {
        var sibling = Guid.NewGuid();
        await harness.Sql.AddChildAsync(familyId, sibling, 6);
        await Seed.StartAsync(childId, "gegp103", Day);
        await Seed.StartAsync(childId, "gegp10", Day);
        await Seed.StartAsync(sibling, "gegp103", Day);

        Assert.Single(await Repository.AttemptsAsync(familyId, childId, NumberPlay, CancellationToken.None));
        Assert.Equal(2, (await Repository.AttemptsAsync(familyId, childId, ["gegp103", "gegp10"], CancellationToken.None)).Count);
    }

    [Fact]
    public async Task AttemptsAsync_AnotherFamilysProgress_IsNeverReturned()
    {
        await Seed.StartAsync(childId, "gegp103", Day);

        Assert.Empty(await Repository.AttemptsAsync(Guid.NewGuid(), childId, NumberPlay, CancellationToken.None));
    }

    [Fact]
    public async Task AttemptsAsync_WithoutAFamilyId_IsRefused() =>
        await Assert.ThrowsAsync<ArgumentException>(() => Repository.AttemptsAsync(Guid.Empty, childId, NumberPlay, CancellationToken.None));

    [Fact]
    public async Task RemovingTheChild_RemovesEveryProgressRowOfIt_AndOnlyThatChilds()
    {
        var sibling = Guid.NewGuid();
        await harness.Sql.AddChildAsync(familyId, sibling, 6);
        foreach (var child in new[] { childId, sibling })
        {
            await Seed.StartAsync(child, "gegp103", Day);
            await Seed.CheckAsync(child, "gegp103", Day, ("c1", true));
        }

        await harness.ChildRepository().RemoveAsync(familyId, childId, CancellationToken.None);

        Assert.Equal(0, await harness.Sql.ProgressRowsAsync(childId));
        Assert.Equal(4, await harness.Sql.ProgressRowsAsync(sibling));
    }

    public void Dispose() => harness.Dispose();
}
