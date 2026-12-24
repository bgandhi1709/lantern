using Lantern.Api.Tests.Infrastructure;
using Lantern.Core.Constants;
using Lantern.Core.Exceptions;
using Lantern.Core.Models;
using Lantern.Repository;
using Microsoft.Extensions.Caching.Memory;

namespace Lantern.Api.Tests.Storage;

[Collection(ApiCollection.Name)]
public sealed class ContentRepositoryTests(CosmosFixture cosmos)
{
    private static readonly Chapter[] English =
    [
        new("ssc1-english-01", "ssc1-english", 1, "Unit One", "Rhymes, letters and greetings.", null),
        new("ssc1-english-02", "ssc1-english", 2, "Unit Two", "Colours, numbers and the family.", null),
    ];

    private static readonly Guid Aarya = Guid.Parse("aaaaaaaa-0000-4000-8000-000000000001");
    private static readonly Guid Rohan = Guid.Parse("aaaaaaaa-0000-4000-8000-000000000002");

    private static readonly Subject EnglishSubject = new("english", "English", "english", English.Length);

    private ContentRepository Repository => RepositoryWith(new MemoryCache(new MemoryCacheOptions { SizeLimit = 100 }));

    private ContentRepository RepositoryWith(IMemoryCache cache) => new(cosmos.Content, TestServices.Json, TestServices.Layout, cache, KeptWhileUnused);

    private static readonly TimeSpan KeptWhileUnused = TimeSpan.FromMinutes(30);

    [Fact]
    public async Task ClassAsync_AClassThatIsLoaded_ReturnsItsManifest()
    {
        await ContentSeed.PutClassAsync(cosmos.Content, BoardType.Ssc, 1, (EnglishSubject, English));

        var manifest = await Repository.ClassAsync(Aarya, BoardType.Ssc, 1, CancellationToken.None);

        Assert.Equal(1, manifest.Class);
        var subject = Assert.Single(manifest.Subjects);
        Assert.Equal(("english", "English", "english", 2), (subject.SubjectId, subject.Name, subject.Icon, subject.ChapterCount));
        Assert.Equal(English, subject.Chapters);
    }

    [Fact]
    public async Task ClassAsync_ReadTwiceByOneFamily_KeepsTheFirstRead_ButAnotherFamilyReadsItsOwn()
    {
        var repository = Repository;
        await ContentSeed.PutClassAsync(cosmos.Content, BoardType.Ssc, 6, (EnglishSubject, English));
        await repository.ClassAsync(Aarya, BoardType.Ssc, 6, CancellationToken.None);
        await ContentSeed.RemoveClassAsync(cosmos.Content, BoardType.Ssc, 6);

        var kept = await repository.ClassAsync(Aarya, BoardType.Ssc, 6, CancellationToken.None);

        Assert.Equal(["english"], kept.Subjects.Select(subject => subject.SubjectId));
        await Assert.ThrowsAsync<LanternException>(() => repository.ClassAsync(Rohan, BoardType.Ssc, 6, CancellationToken.None));
    }

    [Fact]
    public async Task ForgetFamily_DropsEverythingTheFamilyKept_AndLeavesOtherFamilies()
    {
        var repository = Repository;
        await ContentSeed.PutClassAsync(cosmos.Content, BoardType.Ssc, 8, (EnglishSubject, English));
        await repository.ClassAsync(Aarya, BoardType.Ssc, 8, CancellationToken.None);
        await repository.ClassAsync(Rohan, BoardType.Ssc, 8, CancellationToken.None);
        await ContentSeed.RemoveClassAsync(cosmos.Content, BoardType.Ssc, 8);

        repository.ForgetFamily(Aarya);
        repository.ForgetFamily(Guid.NewGuid());

        await Assert.ThrowsAsync<LanternException>(() => repository.ClassAsync(Aarya, BoardType.Ssc, 8, CancellationToken.None));
        Assert.Equal(8, (await repository.ClassAsync(Rohan, BoardType.Ssc, 8, CancellationToken.None)).Class);
    }

    [Fact]
    public async Task ClassAsync_UnusedForLongerThanTheKeepTime_IsReadAgain()
    {
        var clock = new StoppedClock();
        var repository = RepositoryWith(new MemoryCache(new MemoryCacheOptions { SizeLimit = 100, Clock = clock }));
        await ContentSeed.PutClassAsync(cosmos.Content, BoardType.Ssc, 8, (EnglishSubject, English));
        await repository.ClassAsync(Aarya, BoardType.Ssc, 8, CancellationToken.None);
        await ContentSeed.RemoveClassAsync(cosmos.Content, BoardType.Ssc, 8);

        clock.UtcNow += KeptWhileUnused + TimeSpan.FromSeconds(1);

        await Assert.ThrowsAsync<LanternException>(() => repository.ClassAsync(Aarya, BoardType.Ssc, 8, CancellationToken.None));
    }

    [Fact]
    public async Task ClassAsync_WhenTheWholeCacheIsFull_KeepsNothingMore()
    {
        var repository = RepositoryWith(new MemoryCache(new MemoryCacheOptions { SizeLimit = 1 }));
        await ContentSeed.PutClassAsync(cosmos.Content, BoardType.Ssc, 10, (EnglishSubject, English));
        await ContentSeed.PutClassAsync(cosmos.Content, BoardType.Ssc, 11, (EnglishSubject, English));
        await repository.ClassAsync(Aarya, BoardType.Ssc, 10, CancellationToken.None);
        await repository.ClassAsync(Rohan, BoardType.Ssc, 11, CancellationToken.None);
        await ContentSeed.RemoveClassAsync(cosmos.Content, BoardType.Ssc, 11);

        await Assert.ThrowsAsync<LanternException>(() => repository.ClassAsync(Rohan, BoardType.Ssc, 11, CancellationToken.None));
    }

    [Fact]
    public async Task PlanAsync_AChapterWithNoPlanYet_IsReadAgainNextTime_SoALaterPlanShows()
    {
        var repository = Repository;
        await ContentSeed.PutClassAsync(cosmos.Content, BoardType.Cbse, 7, (EnglishSubject, English));
        await PlanSeed.RemoveAsync(cosmos.Content, BoardType.Cbse, 7);
        await AssertNoPlanAsync(repository, BoardType.Cbse, 7);
        await PlanSeed.PutAsync(cosmos.Content, BoardType.Cbse, 7);

        var plan = await repository.PlanAsync(Aarya, BoardType.Cbse, 7, PlanSeed.Chapter, CancellationToken.None);

        Assert.Equal(2, plan.Count);
    }

    [Fact]
    public async Task PlanAsync_KeepsHalfTheClassesChapters_DroppingTheOneOpenedLongestAgo()
    {
        const string Other = "zzbk102";
        var repository = Repository;
        await ContentSeed.PutClassAsync(cosmos.Content, BoardType.Ssc, 9, (EnglishSubject, English));
        await PlanSeed.PutAsync(cosmos.Content, BoardType.Ssc, 9, PlanSeed.Chapter, PlanSeed.Plan(), PlanSeed.RefinedChapter());
        await PlanSeed.PutAsync(cosmos.Content, BoardType.Ssc, 9, Other, PlanSeed.Plan(), PlanSeed.RefinedChapter());
        await repository.PlanAsync(Aarya, BoardType.Ssc, 9, PlanSeed.Chapter, CancellationToken.None);
        await repository.PlanAsync(Aarya, BoardType.Ssc, 9, Other, CancellationToken.None);
        await PlanSeed.RemoveAsync(cosmos.Content, BoardType.Ssc, 9, PlanSeed.Chapter);
        await PlanSeed.RemoveAsync(cosmos.Content, BoardType.Ssc, 9, Other);

        Assert.NotNull(await repository.PlanAsync(Aarya, BoardType.Ssc, 9, Other, CancellationToken.None));
        await AssertNoPlanAsync(repository, BoardType.Ssc, 9);
    }

    [Fact]
    public async Task ClassAsync_AClassWithNoClassDocument_IsContentNotReady()
    {
        await ContentSeed.RemoveClassAsync(cosmos.Content, BoardType.Cbse, 9);

        await AssertNotReadyAsync(BoardType.Cbse, 9);
    }

    [Fact]
    public async Task ClassAsync_ReadsOnlyTheBoardsOwnClass()
    {
        await ContentSeed.PutClassAsync(cosmos.Content, BoardType.Cbse, 4, (EnglishSubject, English));
        await ContentSeed.RemoveClassAsync(cosmos.Content, BoardType.Ssc, 4);

        await AssertNotReadyAsync(BoardType.Ssc, 4);
    }

    [Fact]
    public async Task ClassAsync_ASchemaItDoesNotKnow_Throws_NeverAnEmptyAnswer()
    {
        await ContentSeed.PutClassRawAsync(cosmos.Content, BoardType.Cbse, 10, ContentSeed.ManifestJson("class-manifest-v9", "cbse", 10, (EnglishSubject, English)));

        await Assert.ThrowsAsync<InvalidOperationException>(() => Repository.ClassAsync(Aarya, BoardType.Cbse, 10, CancellationToken.None));
    }

    [Fact]
    public async Task ClassAsync_ASubjectWhoseCountDoesNotMatchItsChapters_Throws()
    {
        var manifest = ContentSeed.ManifestJson("class-manifest-v1", "cbse", 2, (EnglishSubject, English)).Replace("\"chapterCount\":2", "\"chapterCount\":5", StringComparison.Ordinal);
        await ContentSeed.PutClassRawAsync(cosmos.Content, BoardType.Cbse, 2, manifest);

        await Assert.ThrowsAsync<InvalidOperationException>(() => Repository.ClassAsync(Aarya, BoardType.Cbse, 2, CancellationToken.None));
    }

    [Fact]
    public async Task ClassAsync_ADocumentWithNoManifest_Throws()
    {
        await ContentSeed.PutClassRawAsync(cosmos.Content, BoardType.Ssc, 5, "null");

        await Assert.ThrowsAsync<InvalidOperationException>(() => Repository.ClassAsync(Aarya, BoardType.Ssc, 5, CancellationToken.None));
    }

    [Fact]
    public async Task PlanAsync_JoinsThePlanWithItsRefinedChapter_InThePlansOrder()
    {
        await ContentSeed.PutClassAsync(cosmos.Content, BoardType.Cbse, 6, (EnglishSubject, English));
        await PlanSeed.PutAsync(cosmos.Content, BoardType.Cbse, 6);

        var concepts = await Repository.PlanAsync(Aarya, BoardType.Cbse, 6, PlanSeed.Chapter, CancellationToken.None);

        Assert.Equal([PlanSeed.First, PlanSeed.Second], concepts.Select(concept => concept.ConceptId));
        var first = concepts[0];
        Assert.Equal((1, "Equal shares", "Splitting a set so each person gets the same."), (first.Number, first.Name, first.Summary));
        Assert.Equal(
            ("Explain zzbk101-c1.", "Shown zzbk101-c1.", "Together zzbk101-c1.", "Careful zzbk101-c1.", "Note zzbk101-c1.", "Check zzbk101-c1."),
            (first.Explain, first.HowTheBookShowsIt, first.DoItTogether, first.WatchOut, first.ParentNote, first.QuickCheck)
        );
        Assert.Equal(
            [("How many each?", "Three each.", "Share nine buttons among three cups."), ("What is left?", "Nothing is left.", "Count what stays on the table.")],
            first.Recall.Select(question => (question.Question, question.Answer, question.TryAtHome))
        );
        Assert.True(first.HasVideo);
        Assert.False(concepts[1].HasVideo);
        Assert.Equal(["Why is one left?"], concepts[1].Recall.Select(question => question.Question));
    }

    [Fact]
    public async Task PlanAsync_AChapterWithNoPlan_IsNull()
    {
        await PlanSeed.RemoveAsync(cosmos.Content, BoardType.Ssc, 6);

        await AssertNoPlanAsync(Repository, BoardType.Ssc, 6);
    }

    [Fact]
    public async Task PlanAsync_ReadsOnlyTheClassesOwnPartition()
    {
        await PlanSeed.PutAsync(cosmos.Content, BoardType.Cbse, 7);
        await PlanSeed.RemoveAsync(cosmos.Content, BoardType.Ssc, 7);

        await AssertNoPlanAsync(Repository, BoardType.Ssc, 7);
    }

    [Fact]
    public async Task PlanAsync_ARecallIdTheChapterLacks_Throws_NeverABlankQuestion()
    {
        var plan = PlanSeed.Plan();
        plan["concepts"]![0]!["recall"] = new System.Text.Json.Nodes.JsonArray("zzbk101-c1-q9");
        await PlanSeed.PutAsync(cosmos.Content, BoardType.Cbse, 1, plan, PlanSeed.RefinedChapter());

        await Assert.ThrowsAsync<InvalidOperationException>(() => Repository.PlanAsync(Aarya, BoardType.Cbse, 1, PlanSeed.Chapter, CancellationToken.None));
    }

    [Fact]
    public async Task PlanAsync_AConceptTheChapterLacks_Throws()
    {
        var plan = PlanSeed.Plan();
        plan["concepts"]![1]!["concept_id"] = "zzbk101-c9";
        await PlanSeed.PutAsync(cosmos.Content, BoardType.Ssc, 1, plan, PlanSeed.RefinedChapter());

        await Assert.ThrowsAsync<InvalidOperationException>(() => Repository.PlanAsync(Aarya, BoardType.Ssc, 1, PlanSeed.Chapter, CancellationToken.None));
    }

    [Fact]
    public async Task PlanAsync_APlanWithNoRefinedChapter_Throws()
    {
        await PlanSeed.RemoveAsync(cosmos.Content, BoardType.Cbse, 3);
        await PlanSeed.PutAsync(cosmos.Content, BoardType.Cbse, 3, PlanSeed.Plan(), null);

        await Assert.ThrowsAsync<InvalidOperationException>(() => Repository.PlanAsync(Aarya, BoardType.Cbse, 3, PlanSeed.Chapter, CancellationToken.None));
    }

    private async Task AssertNotReadyAsync(BoardType board, int classLevel) =>
        Assert.Equal(
            LanternErrorCode.ContentNotReady,
            (await Assert.ThrowsAsync<LanternException>(() => Repository.ClassAsync(Aarya, board, classLevel, CancellationToken.None))).Code
        );

    private static async Task AssertNoPlanAsync(ContentRepository repository, BoardType board, int classLevel) =>
        Assert.Equal(
            LanternErrorCode.PlanNotFound,
            (await Assert.ThrowsAsync<LanternException>(() => repository.PlanAsync(Aarya, board, classLevel, PlanSeed.Chapter, CancellationToken.None))).Code
        );
}
