using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Azure.Storage.Blobs;
using Lantern.Api.Models;
using Lantern.Api.Tests.Infrastructure;
using Lantern.Core.Constants;
using Lantern.Core.Models;
using Lantern.Repository;
using Lantern.Repository.Entities;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;

namespace Lantern.Api.Tests.Controllers;

[Collection(ApiCollection.Name)]
public sealed class PlansTests(AzuriteFixture azurite, SqlFixture sql, CosmosFixture cosmos) : IDisposable
{
    private const int PlanClass = 5;
    private const string Unplanned = "zzbk102";

    private static readonly Chapter[] Sharing =
    [
        new(PlanSeed.Chapter, PlanSeed.Book, 1, "Sharing Fairly", "Making equal groups.", 2),
        new(Unplanned, PlanSeed.Book, 2, "Measuring", "Longer and shorter.", null),
    ];

    private static readonly (Subject Subject, Chapter[] Chapters)[] ClassFive = [(new Subject("mathematics", "Mathematics", "maths", Sharing.Length), Sharing)];

    private readonly LanternApiFactory factory = new(azurite.ConnectionString, sql.ConnectionString, cosmos.Settings);

    [Fact]
    public async Task Get_APlannedChapter_ReturnsTheWholePlan_JoinedWithItsChapter_InBookOrder()
    {
        using var client = Client(NewUid());
        var child = await ReadyChildAsync(client);

        var response = await client.GetAsync(PlanOf(child, PlanSeed.Chapter));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var plan = (await response.Content.ReadFromJsonAsync<JsonNode>())!;
        Assert.Equal(
            (PlanSeed.Chapter, 1, "Sharing Fairly", "Making equal groups.", "mathematics", "Mathematics", PlanClass),
            ((string)plan["chapterId"]!, (int)plan["number"]!, (string)plan["title"]!, (string)plan["summary"]!, (string)plan["subjectId"]!, (string)plan["subjectName"]!, (int)plan["classLevel"]!)
        );
        AssertJson(
            """
            { "conceptId": "zzbk101-c1", "number": 1, "name": "Equal shares", "summary": "Splitting a set so each person gets the same.",
              "explain": "Explain zzbk101-c1.", "howTheBookShowsIt": "Shown zzbk101-c1.", "doItTogether": "Together zzbk101-c1.",
              "watchOut": "Careful zzbk101-c1.", "parentNote": "Note zzbk101-c1.", "quickCheck": "Check zzbk101-c1.",
              "recall": [
                { "question": "How many each?", "answer": "Three each.", "tryAtHome": "Share nine buttons among three cups." },
                { "question": "What is left?", "answer": "Nothing is left.", "tryAtHome": "Count what stays on the table." }
              ],
              "hasVideo": true }
            """,
            plan["concepts"]![0]!.ToJsonString()
        );
        Assert.Equal(("zzbk101-c2", 2, false), ((string)plan["concepts"]![1]!["conceptId"]!, (int)plan["concepts"]![1]!["number"]!, (bool)plan["concepts"]![1]!["hasVideo"]!));
        Assert.Equal(2, plan["concepts"]!.AsArray().Count);
        Assert.DoesNotContain("Name the leftover.", plan.ToJsonString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Get_AChapterWithNoPlan_Is404PlanNotFound()
    {
        using var client = Client(NewUid());
        var child = await ReadyChildAsync(client);

        var response = await client.GetAsync(PlanOf(child, Unplanned));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("plan-not-found", await response.ProblemCodeAsync());
    }

    [Theory]
    [InlineData("gegp101")]
    [InlineData("zzzz999")]
    public async Task Get_AChapterOutsideTheChildsClass_OrUnknown_Is404ChapterNotFound(string chapterId)
    {
        using var client = Client(NewUid());
        var child = await ReadyChildAsync(client);

        var response = await client.GetAsync(PlanOf(child, chapterId));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("chapter-not-found", await response.ProblemCodeAsync());
    }

    [Theory]
    [InlineData("plan")]
    [InlineData("plan/progress")]
    [InlineData("concepts/zzbk101-c1/video")]
    [InlineData("concepts/zzbk101-c1/poster")]
    public async Task AnotherFamilysChild_IsExactlyAsNotFoundAsAnIdThatDoesNotExist(string path)
    {
        using var owner = Client(NewUid());
        using var stranger = Client(NewUid());
        var child = await ReadyChildAsync(owner);
        await ReadyChildAsync(stranger);

        var theirs = await stranger.GetAsync(Of(child.ChildId, path));
        var unknown = await stranger.GetAsync(Of(Guid.NewGuid(), path));

        Assert.Equal(HttpStatusCode.NotFound, theirs.StatusCode);
        var theirText = await ProblemTextAsync(theirs);
        Assert.EndsWith("|child-not-found", theirText);
        Assert.Equal(await ProblemTextAsync(unknown), theirText);
    }

    [Theory]
    [InlineData(ConceptMedia.Video, "video", "video/mp4")]
    [InlineData(ConceptMedia.Poster, "poster", "image/webp")]
    public async Task Media_OfAConceptWithAVideo_IsItsBytes_TypedAndNeverStored(ConceptMedia media, string route, string contentType)
    {
        using var client = Client(NewUid());
        var child = await ReadyChildAsync(client);

        var response = await client.GetAsync(Of(child.ChildId, $"concepts/{PlanSeed.First}/{route}"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(contentType, response.Content.Headers.ContentType!.MediaType);
        Assert.True(response.Headers.CacheControl!.NoStore);
        Assert.Equal($"{media} of {PlanSeed.First}", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Video_ARangeRequest_IsPartialContent()
    {
        using var client = Client(NewUid());
        var child = await ReadyChildAsync(client);
        using var request = new HttpRequestMessage(HttpMethod.Get, Of(child.ChildId, $"concepts/{PlanSeed.First}/video"));
        request.Headers.Range = new System.Net.Http.Headers.RangeHeaderValue(0, 4);

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.PartialContent, response.StatusCode);
        Assert.Equal("Video", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Media_OfAConceptWithNoVideo_Is404MediaNotFound_EvenIfAFileIsThere()
    {
        using var client = Client(NewUid());
        var child = await ReadyChildAsync(client);
        await PutMediaAsync(PlanSeed.Second, "video.mp4", "stray");

        var response = await client.GetAsync(Of(child.ChildId, $"concepts/{PlanSeed.Second}/video"));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("media-not-found", await response.ProblemCodeAsync());
    }

    [Fact]
    public async Task Media_ThePlanPromisesButTheBoardLacks_Is404MediaNotFound()
    {
        using var client = Client(NewUid());
        var child = await ReadyChildAsync(client);
        await Container().DeleteBlobIfExistsAsync($"plans/{PlanSeed.Book}/{PlanSeed.Chapter}/{PlanSeed.First}/poster.webp");

        var response = await client.GetAsync(Of(child.ChildId, $"concepts/{PlanSeed.First}/poster"));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("media-not-found", await response.ProblemCodeAsync());
    }

    [Theory]
    [InlineData("concepts/..%2F..%2Fsecret/video")]
    [InlineData("concepts/%2E%2E/video")]
    [InlineData("concepts/zzbk101-c1%2Fvideo.mp4/video")]
    [InlineData("concepts/gegp101-c1/video")]
    [InlineData("concepts/ZZBK101-C1/video")]
    public async Task Media_APathShapedOrForeignConceptId_Is404_AndReadsNothing(string path)
    {
        using var client = Client(NewUid());
        var child = await ReadyChildAsync(client);

        var response = await client.GetAsync(Of(child.ChildId, path));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.DoesNotContain("Video of", await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Media_OfAConceptNotInThePlan_Is404ConceptNotFound()
    {
        using var client = Client(NewUid());
        var child = await ReadyChildAsync(client);

        var response = await client.GetAsync(Of(child.ChildId, "concepts/zzbk101-c9/video"));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("concept-not-found", await response.ProblemCodeAsync());
    }

    [Fact]
    public async Task Media_OfAChapterOutsideTheChildsClass_Is404ChapterNotFound()
    {
        using var client = Client(NewUid());
        var child = await ReadyChildAsync(client);

        var response = await client.GetAsync(Of(child.ChildId, $"concepts/{PlanSeed.First}/video", "gegp101"));

        Assert.Equal("chapter-not-found", await response.ProblemCodeAsync());
    }

    [Fact]
    public async Task WithoutAToken_Is401_AndACallerWhoNeverRegistered_Is404NotRegistered()
    {
        using var anonymous = factory.CreateClient();
        using var unregistered = Client(NewUid());

        foreach (var path in new[] { "plan", $"concepts/{PlanSeed.First}/video" })
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(Of(Guid.NewGuid(), path))).StatusCode);
            Assert.Equal("not-registered", await (await unregistered.GetAsync(Of(Guid.NewGuid(), path))).ProblemCodeAsync());
        }
    }

    [Fact]
    public async Task PastThePerMinuteLimit_Is429_ForThatCallerOnly()
    {
        using var noisy = Client(NewUid());
        using var quiet = Client(NewUid());
        var child = await ReadyChildAsync(quiet);

        HttpStatusCode last = default;
        for (var n = 0; n < 40; n++)
        {
            last = (await noisy.GetAsync(Of(Guid.NewGuid(), $"concepts/{PlanSeed.First}/video"))).StatusCode;
        }

        Assert.Equal(HttpStatusCode.TooManyRequests, last);
        Assert.Equal(HttpStatusCode.OK, (await quiet.GetAsync(PlanOf(child, PlanSeed.Chapter))).StatusCode);
    }

    [Fact]
    public async Task ErrorsAndLogs_HoldNoBlobPath()
    {
        using var client = Client(NewUid());
        var child = await ReadyChildAsync(client);

        var response = await client.GetAsync(Of(child.ChildId, $"concepts/{PlanSeed.Second}/poster"));

        Assert.DoesNotContain("plans/", await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task EraseTheFamily_DropsThePlansItKept_AtOnce()
    {
        using var client = Client(NewUid());
        var child = await ReadyChildAsync(client);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(PlanOf(child, PlanSeed.Chapter))).StatusCode);
        var kept = factory.Services.GetRequiredKeyedService<IMemoryCache>(ContentRepository.CacheKey);
        var planKey = $"content:{child.FamilyId:N}:plan:{TestServices.Layout.ClassKey(BoardType.Cbse, PlanClass)}/{PlanSeed.Chapter}";
        Assert.True(kept.TryGetValue(planKey, out _));

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteFamilyAsync()).StatusCode);

        Assert.False(kept.TryGetValue(planKey, out _));
        Assert.False(kept.TryGetValue($"content:{child.FamilyId:N}", out _));
    }

    [Fact]
    public async Task Progress_OfAPlanOnlyOpened_IsNotStarted_AndTheChapterStaysNotStarted()
    {
        using var client = Client(NewUid());
        var child = await ReadyChildAsync(client);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(PlanOf(child, PlanSeed.Chapter))).StatusCode);

        var progress = await client.GetStringAsync(ProgressOf(child.ChildId));

        AssertProgress(false, null, progress);
        Assert.Equal("not-started", await StateOfAsync(client, child.ChildId));
    }

    [Fact]
    public async Task Start_ThePlanOfTheChapter_MakesItPlanned_WithAttemptOne_AndRecordsConceptOneOpened_WithNothingChecked()
    {
        using var client = Client(NewUid());
        var child = await ReadyChildAsync(client);
        var planId = (string)(await client.GetFromJsonAsync<JsonNode>(PlanOf(child, PlanSeed.Chapter)))!["planId"]!;

        var response = await StartAsync(client, child.ChildId, planId);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        AssertProgress(true, 1, await response.Content.ReadAsStringAsync());
        AssertProgress(true, 1, await client.GetStringAsync(ProgressOf(child.ChildId)));
        var chapter = await ChapterAsync(client, child.ChildId);
        Assert.Equal(("planned", 1, 0, "continue"), ((string)chapter["state"]!, (int)chapter["attemptCount"]!, (int)chapter["conceptsChecked"]!, (string)chapter["action"]!));
        Assert.Equal([PlanSeed.First], (await ConceptRowsAsync(child.ChildId)).Select(row => row.ConceptId));
    }

    [Fact]
    public async Task Start_AgainOrTwiceAtOnce_ReturnsTheSameOpenPlan_AndStartsNothingNew()
    {
        using var client = Client(NewUid());
        var child = await ReadyChildAsync(client);

        var together = await Task.WhenAll(StartAsync(client, child.ChildId), StartAsync(client, child.ChildId), StartAsync(client, child.ChildId));
        var again = await StartAsync(client, child.ChildId);

        foreach (var response in together.Append(again))
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            AssertProgress(true, 1, await response.Content.ReadAsStringAsync());
        }

        Assert.Equal(1, (int)(await ChapterAsync(client, child.ChildId))["attemptCount"]!);
    }

    [Fact]
    public async Task Start_BySecondChildOfTheFamily_SharesThePlanRow_AndKeepsItsOwnProgress()
    {
        using var client = Client(NewUid());
        var first = await ReadyChildAsync(client);
        var second = Guid.NewGuid();
        var added = await client.PostAsJsonAsync(
            ApiClientExtensions.Children,
            new ChildAddModel { ChildId = second, Name = Locked("Second"), ClassLevel = PlanClass, BirthYear = Locked("2018"), School = Locked("School") }
        );
        Assert.True(added.IsSuccessStatusCode);
        Assert.Equal(HttpStatusCode.OK, (await StartAsync(client, first.ChildId)).StatusCode);
        AssertProgress(false, null, await client.GetStringAsync(ProgressOf(second)));

        Assert.Equal(HttpStatusCode.OK, (await StartAsync(client, second)).StatusCode);

        var probe = new SqlProbe(sql.ConnectionString);
        Assert.Single(await probe.RowsAsync<PlanEntity>(plan => plan.PlanId == PlanId));
        Assert.Equal(2, (await probe.RowsAsync<PlanProgressEntity>(row => row.ChildId == first.ChildId || row.ChildId == second)).Count);
    }

    [Theory]
    [InlineData("plan:zzbk102")]
    [InlineData("plan:zzzz999")]
    public async Task Start_APlanIdThatIsNotTheChaptersPlan_Is404PlanNotFound_AndStartsNothing(string planId)
    {
        using var client = Client(NewUid());
        var child = await ReadyChildAsync(client);

        var response = await StartAsync(client, child.ChildId, planId);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("plan-not-found", await response.ProblemCodeAsync());
        Assert.Equal("not-started", await StateOfAsync(client, child.ChildId));
    }

    [Fact]
    public async Task Start_AnotherFamilysChild_IsExactlyAsNotFoundAsAnIdThatDoesNotExist_AndStartsNothing()
    {
        using var owner = Client(NewUid());
        using var stranger = Client(NewUid());
        var child = await ReadyChildAsync(owner);
        await ReadyChildAsync(stranger);

        var theirs = await StartAsync(stranger, child.ChildId);
        var unknown = await StartAsync(stranger, Guid.NewGuid());

        var theirText = await ProblemTextAsync(theirs);
        Assert.Equal("child-not-found", theirText.Split('|')[^1]);
        Assert.Equal((await ProblemTextAsync(unknown)).Split('|')[^1], theirText.Split('|')[^1]);
        Assert.Equal("not-started", await StateOfAsync(owner, child.ChildId));
    }

    [Fact]
    public async Task Progress_BeforeStart_ShowsConceptOneCurrent_AndNothingChecked()
    {
        using var client = Client(NewUid());
        var child = await ReadyChildAsync(client);

        var progress = await client.GetStringAsync(ProgressOf(child.ChildId));

        AssertConcepts(PlanSeed.First, [(PlanSeed.First, false), (PlanSeed.Second, false)], progress);
    }

    [Fact]
    public async Task Opened_AConceptOfAStartedPlan_RecordsIt_AndOpeningItAgain_OnlyMovesItsLastOpenedTime()
    {
        using var client = Client(NewUid());
        var child = await ReadyChildAsync(client);
        await StartAsync(client, child.ChildId);
        var first = factory.Clock.GetUtcNow();

        var opened = await OpenedAsync(client, child.ChildId, PlanSeed.First);
        factory.Clock.Advance(TimeSpan.FromMinutes(5));
        var again = await OpenedAsync(client, child.ChildId, PlanSeed.First);

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK), (opened.StatusCode, again.StatusCode));
        AssertConcepts(PlanSeed.First, [(PlanSeed.First, false), (PlanSeed.Second, false)], await again.Content.ReadAsStringAsync());
        var row = Assert.Single(await ConceptRowsAsync(child.ChildId));
        Assert.Equal((first, first.AddMinutes(5)), (row.OpenedAt, row.LastOpenedAt));
    }

    [Fact]
    public async Task Opened_SeveralAtOnce_KeepOneRow()
    {
        using var client = Client(NewUid());
        var child = await ReadyChildAsync(client);
        await StartAsync(client, child.ChildId);

        var responses = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => OpenedAsync(client, child.ChildId, PlanSeed.First)));

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));
        Assert.Single(await ConceptRowsAsync(child.ChildId));
    }

    [Fact]
    public async Task Opened_ALaterConcept_WhileTheOneBeforeIsNotChecked_IsRecorded()
    {
        using var client = Client(NewUid());
        var child = await ReadyChildAsync(client);
        await StartAsync(client, child.ChildId);

        var response = await OpenedAsync(client, child.ChildId, PlanSeed.Second);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal([PlanSeed.First, PlanSeed.Second], (await ConceptRowsAsync(child.ChildId)).Select(row => row.ConceptId).Order());
    }

    [Fact]
    public async Task Progress_WithConceptOneChecked_MakesConceptTwoCurrent()
    {
        using var client = Client(NewUid());
        var child = await ReadyChildAsync(client);
        await StartAsync(client, child.ChildId);
        await Seed.CheckAsync(child.ChildId, PlanSeed.Chapter, factory.Clock.GetUtcNow(), (PlanSeed.First, true));

        var progress = await client.GetStringAsync(ProgressOf(child.ChildId));

        AssertConcepts(PlanSeed.Second, [(PlanSeed.First, true), (PlanSeed.Second, false)], progress);
        Assert.Equal("continue", (string)(await ChapterAsync(client, child.ChildId))["action"]!);
    }

    [Fact]
    public async Task Progress_WithEveryConceptChecked_HasNoCurrentConcept_AndTheChapterOffersOpenPlan()
    {
        using var client = Client(NewUid());
        var child = await ReadyChildAsync(client);
        await StartAsync(client, child.ChildId);
        await Seed.CheckAsync(child.ChildId, PlanSeed.Chapter, factory.Clock.GetUtcNow(), (PlanSeed.First, true), (PlanSeed.Second, false));

        var progress = await client.GetStringAsync(ProgressOf(child.ChildId));

        AssertConcepts(null, [(PlanSeed.First, true), (PlanSeed.Second, true)], progress);
        Assert.Equal("open-plan", (string)(await ChapterAsync(client, child.ChildId))["action"]!);
    }

    [Fact]
    public async Task Opened_OnAPlanNotStarted_RecordsNothing_AndAnswersNotStarted()
    {
        using var client = Client(NewUid());
        var child = await ReadyChildAsync(client);

        var response = await OpenedAsync(client, child.ChildId, PlanSeed.First);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        AssertProgress(false, null, await response.Content.ReadAsStringAsync());
        Assert.Empty(await ConceptRowsAsync(child.ChildId));
        Assert.Equal("not-started", await StateOfAsync(client, child.ChildId));
    }

    [Theory]
    [InlineData("zzbk102-c1")]
    [InlineData("zzzz")]
    public async Task Opened_AConceptThePlanDoesNotHold_Is404ConceptNotFound_AndRecordsNothing(string conceptId)
    {
        using var client = Client(NewUid());
        var child = await ReadyChildAsync(client);
        await StartAsync(client, child.ChildId);
        var started = await OpenedRowsAsync(child.ChildId);

        var response = await OpenedAsync(client, child.ChildId, conceptId);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("concept-not-found", await response.ProblemCodeAsync());
        Assert.Equal(started, await OpenedRowsAsync(child.ChildId));
    }

    [Fact]
    public async Task Opened_AnotherFamilysChild_IsExactlyAsNotFoundAsAnIdThatDoesNotExist_AndRecordsNothing()
    {
        using var owner = Client(NewUid());
        using var stranger = Client(NewUid());
        var child = await ReadyChildAsync(owner);
        await ReadyChildAsync(stranger);
        await StartAsync(owner, child.ChildId);
        var started = await OpenedRowsAsync(child.ChildId);
        factory.Clock.Advance(TimeSpan.FromMinutes(5));

        var theirs = await OpenedAsync(stranger, child.ChildId, PlanSeed.First);
        var unknown = await OpenedAsync(stranger, Guid.NewGuid(), PlanSeed.First);

        var theirText = await ProblemTextAsync(theirs);
        Assert.Equal("child-not-found", theirText.Split('|')[^1]);
        Assert.Equal((await ProblemTextAsync(unknown)).Split('|')[^1], theirText.Split('|')[^1]);
        Assert.Equal(started, await OpenedRowsAsync(child.ChildId));
    }

    public void Dispose() => factory.Dispose();

    private async Task<(Guid FamilyId, Guid ChildId)> ReadyChildAsync(HttpClient client)
    {
        await ContentSeed.PutClassAsync(cosmos.Content, BoardType.Cbse, PlanClass, ClassFive);
        await PlanSeed.PutAsync(cosmos.Content, BoardType.Cbse, PlanClass);
        await PutMediaAsync(PlanSeed.First, "video.mp4", $"{ConceptMedia.Video} of {PlanSeed.First}");
        await PutMediaAsync(PlanSeed.First, "poster.webp", $"{ConceptMedia.Poster} of {PlanSeed.First}");
        var family = await RegisterAsync(client);

        return (family.FamilyId, family.Children.Single().ChildId);
    }

    private const string PlanId = $"plan:{PlanSeed.Chapter}";

    private static Uri ProgressOf(Guid childId) => Of(childId, "plan/progress");

    private static Task<HttpResponseMessage> StartAsync(HttpClient client, Guid childId, string planId = PlanId) =>
        client.PostAsJsonAsync(ProgressOf(childId), new { planId });

    private static Task<HttpResponseMessage> OpenedAsync(HttpClient client, Guid childId, string conceptId) =>
        client.PostAsync(Of(childId, $"plan/progress/concepts/{conceptId}/opened"), null);

    private ProgressSeed Seed => new(new SqlProbe(sql.ConnectionString));

    private Task<List<ConceptProgressEntity>> ConceptRowsAsync(Guid childId) => new SqlProbe(sql.ConnectionString).RowsAsync<ConceptProgressEntity>(row => row.ChildId == childId);

    private async Task<List<(string ConceptId, DateTimeOffset LastOpenedAt)>> OpenedRowsAsync(Guid childId) =>
        [.. (await ConceptRowsAsync(childId)).Select(row => (row.ConceptId, row.LastOpenedAt)).Order()];

    private static async Task<JsonNode> ChapterAsync(HttpClient client, Guid childId)
    {
        var page = (await client.GetFromJsonAsync<JsonNode>(new Uri($"/v1/children/{childId}/subjects/mathematics/chapters", UriKind.Relative)))!;

        return page["items"]![0]!;
    }

    private static async Task<string> StateOfAsync(HttpClient client, Guid childId) => (string)(await ChapterAsync(client, childId))["state"]!;

    private BlobContainerClient Container() => azurite.CreateBlobClient().GetBlobContainerClient(TestSettings.NcertContainer);

    private async Task PutMediaAsync(string conceptId, string fileName, string text)
    {
        var container = Container();
        await container.CreateIfNotExistsAsync();
        await container.GetBlobClient($"plans/{PlanSeed.Book}/{PlanSeed.Chapter}/{conceptId}/{fileName}").UploadAsync(BinaryData.FromString(text), overwrite: true);
    }

    private static Uri PlanOf((Guid FamilyId, Guid ChildId) child, string chapterId) => Of(child.ChildId, "plan", chapterId);

    private static Uri Of(Guid childId, string path, string chapterId = PlanSeed.Chapter) =>
        new($"/v1/children/{childId}/chapters/{chapterId}/{path}", UriKind.Relative);

    private static async Task<string> ProblemTextAsync(HttpResponseMessage response)
    {
        var problem = (await response.Content.ReadFromJsonAsync<JsonNode>())!;

        return $"{problem["status"]}|{problem["title"]}|{problem["detail"]}|{problem["code"]}";
    }

    private static void AssertProgress(bool started, int? attemptNumber, string actual)
    {
        var progress = JsonNode.Parse(actual)!;

        Assert.Equal((started, attemptNumber), ((bool)progress["started"]!, (int?)progress["attemptNumber"]));
    }

    private static void AssertConcepts(string current, (string ConceptId, bool Checked)[] expected, string actual)
    {
        var progress = JsonNode.Parse(actual)!;

        Assert.Equal(current, (string)progress["currentConceptId"]);
        Assert.Equal(
            expected,
            progress["concepts"]!.AsArray().Select(concept => ((string)concept!["conceptId"]!, (bool)concept["checked"]!))
        );
    }

    private static void AssertJson(string expected, string actual) =>
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(expected), JsonNode.Parse(actual)), $"Expected {expected}{Environment.NewLine}Actual {actual}");

    private HttpClient Client(string uid) => factory.CreateClient().WithBearer(TestTokens.Create(uid));

    private static string NewUid() => $"uid-{Guid.NewGuid():N}";

    private static string Locked(string plaintext) => $"v1.{Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(plaintext))}.{Guid.NewGuid():N}";

    private static async Task<FamilyModel> RegisterAsync(HttpClient client)
    {
        var body = new FamilyRegisterRequest
        {
            FamilyId = Guid.NewGuid(),
            Region = "Gujarat",
            Board = BoardType.Cbse,
            Language = "gu",
            ParentName = Locked("Parent"),
            ParentEmail = Locked("parent@example.test"),
            RecoveryWrappedKey = Locked("recovery-key"),
            RecoverySalt = Locked("recovery-salt"),
            Consent = new ConsentModel { Accepted = true, NoticeVersion = "2026-09" },
            Children = [new ChildSaveModel { Name = Locked("Child"), ClassLevel = PlanClass, BirthYear = Locked("2018"), School = Locked("School") }],
        };

        var response = await client.RegisterAsync(body);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        return (await response.Content.ReadFromJsonAsync<FamilyModel>())!;
    }
}
