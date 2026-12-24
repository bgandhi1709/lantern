using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Azure.Storage.Blobs.Models;
using Lantern.Api.Models;
using Lantern.Api.Tests.Infrastructure;
using Lantern.Core.Constants;
using Lantern.Core.Models;

namespace Lantern.Api.Tests.Controllers;

[Collection(ApiCollection.Name)]
public sealed class ChaptersTests(AzuriteFixture azurite, SqlFixture sql, CosmosFixture cosmos) : IDisposable
{
    private const int UnloadedClass = 9;
    private const int UnknownSchemaClass = 6;

    private static readonly Chapter[] English =
    [
        new("gepr101", "gepr1", 1, "A Bottle of Dew", "A story that starts from a small, ordinary thing.", null),
        new("gepr102", "gepr1", 2, "A Tale of Two Birds", "Two birds, two ways of living.", null),
    ];

    private static readonly Chapter[] Mathematics =
    [
        new("gegp101", "gegp1", 1, "Large Numbers", "Reading and writing big numbers.", 3),
        new("gegp102", "gegp1", 2, "Fractions", "Parts of a whole.", 3),
        new("gegp201", "gegp2", 1, "Shapes", "Flat shapes and their sides.", 4),
    ];

    private static readonly (Subject Subject, Chapter[] Chapters)[] ClassSeven =
    [
        (new Subject("english", "English", "english", English.Length), English),
        (new Subject("mathematics", "Mathematics", "maths", Mathematics.Length), Mathematics),
    ];

    private readonly LanternApiFactory factory = new(azurite.ConnectionString, sql.ConnectionString, cosmos.Settings);

    [Fact]
    public async Task Get_ASubjectOfAChildWhoseClassIsLoaded_ReturnsItsChaptersInBookOrderAsAPage_WithNoWorkspaceForThem()
    {
        using var client = Client(NewUid());
        var child = await ReadyChildAsync(client, BoardType.Cbse, 7);

        var response = await client.GetAsync(ChaptersOf(child, "english"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        AssertJson(
            """
            {
              "items": [
                { "chapterId": "gepr101", "number": 1, "title": "A Bottle of Dew",     "summary": "A story that starts from a small, ordinary thing.", "state": "not-started", "action": "plan", "attemptCount": 0, "conceptsChecked": 0, "conceptCount": null },
                { "chapterId": "gepr102", "number": 2, "title": "A Tale of Two Birds", "summary": "Two birds, two ways of living.",                    "state": "not-started", "action": "plan", "attemptCount": 0, "conceptsChecked": 0, "conceptCount": null }
              ],
              "nextCursor": null,
              "progress": { "conceptsChecked": 0, "conceptCount": 0, "chaptersComplete": 0, "chapterCount": 2 }
            }
            """,
            await response.Content.ReadAsStringAsync()
        );
        Assert.Empty(await WorkspaceBlobsAsync(child.FamilyId));
    }

    [Fact]
    public async Task Get_ASubjectMadeOfSeveralBooks_ListsAllTheirChapters_NumberedOneToNAcrossTheSubject()
    {
        using var client = Client(NewUid());
        var child = await ReadyChildAsync(client, BoardType.Cbse, 7);

        var page = (await client.GetFromJsonAsync<JsonNode>(ChaptersOf(child, "mathematics")))!;

        Assert.Equal(["gegp101", "gegp102", "gegp201"], page["items"]!.AsArray().Select(item => (string)item!["chapterId"]!));
        Assert.Equal([1, 2, 3], page["items"]!.AsArray().Select(item => (int)item!["number"]!));
    }

    [Fact]
    public async Task Get_ForAnSscChild_ReturnsTheirChapters()
    {
        using var client = Client(NewUid());
        var child = await ReadyChildAsync(client, BoardType.Ssc, 2);

        var page = (await client.GetFromJsonAsync<JsonNode>(ChaptersOf(child, "english")))!;

        Assert.Equal(["gepr101", "gepr102"], page["items"]!.AsArray().Select(item => (string)item!["chapterId"]!));
    }

    [Fact]
    public async Task Get_ASubjectTheChildsClassDoesNotHave_Is404SubjectNotFound()
    {
        using var client = Client(NewUid());
        var child = await ReadyChildAsync(client, BoardType.Cbse, 7);

        var response = await client.GetAsync(ChaptersOf(child, "astronomy"));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("subject-not-found", await response.ProblemCodeAsync());
    }

    [Fact]
    public async Task Get_AChildWhoseClassHasNoClassDocument_Is409ContentNotReady()
    {
        await ContentSeed.RemoveClassAsync(cosmos.Content, BoardType.Cbse, UnloadedClass);
        using var client = Client(NewUid());
        var family = await RegisterAsync(client, BoardType.Cbse, UnloadedClass);

        var response = await client.GetAsync(ChaptersOf((family.FamilyId, family.Children.Single().ChildId), "english"));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("content-not-ready", await response.ProblemCodeAsync());
    }

    [Fact]
    public async Task Get_AnotherFamilysChild_IsExactlyAsNotFoundAsAnIdThatDoesNotExist()
    {
        using var owner = Client(NewUid());
        using var stranger = Client(NewUid());
        var child = await ReadyChildAsync(owner, BoardType.Cbse, 7);
        await RegisterAsync(stranger, BoardType.Cbse, 7);

        var theirs = await stranger.GetAsync(ChaptersOf(child, "english"));
        var unknown = await stranger.GetAsync(ChaptersOf((child.FamilyId, Guid.NewGuid()), "english"));

        Assert.Equal(HttpStatusCode.NotFound, theirs.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
        var theirText = await ProblemTextAsync(theirs);
        Assert.EndsWith("|child-not-found", theirText);
        Assert.Equal(await ProblemTextAsync(unknown), theirText);
    }

    [Fact]
    public async Task Get_AChildBeingDeleted_IsNotFound_EvenThoughTheirClassIsLoaded()
    {
        using var client = Client(NewUid());
        var child = await ReadyChildAsync(client, BoardType.Cbse, 7);
        Assert.Equal(HttpStatusCode.Accepted, (await client.DeleteChildAsync(child.ChildId)).StatusCode);

        var response = await client.GetAsync(ChaptersOf(child, "english"));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("child-not-found", await response.ProblemCodeAsync());
    }

    [Fact]
    public async Task Get_WithALimit_PagesTheChapters_AndTheCursorLeadsToTheRest_KeepingTheRunningNumbers()
    {
        using var client = Client(NewUid());
        var child = await ReadyChildAsync(client, BoardType.Cbse, 7);

        var first = (await client.GetFromJsonAsync<JsonNode>(ChaptersOf(child, "mathematics", "?limit=2")))!;
        var cursor = first["nextCursor"]!.GetValue<string>();
        var second = (await client.GetFromJsonAsync<JsonNode>(ChaptersOf(child, "mathematics", $"?limit=2&cursor={Uri.EscapeDataString(cursor)}")))!;

        Assert.Equal(["gegp101", "gegp102"], first["items"]!.AsArray().Select(item => (string)item!["chapterId"]!));
        Assert.False(string.IsNullOrWhiteSpace(cursor));
        Assert.Equal(["gegp201"], second["items"]!.AsArray().Select(item => (string)item!["chapterId"]!));
        Assert.Equal([3], second["items"]!.AsArray().Select(item => (int)item!["number"]!));
        Assert.Null(second["nextCursor"]);
    }

    public static TheoryData<string> InvalidQueries =>
        new() { "?limit=0", "?limit=101", "?limit=-5", "?cursor=not*base64", CursorAt("abc"), CursorAt("0"), CursorAt("3") };

    private static string CursorAt(string text) => "?cursor=" + Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(text)).TrimEnd('=');

    [Theory]
    [MemberData(nameof(InvalidQueries))]
    public async Task Get_ALimitOrCursorThatIsNotValid_Is400InvalidPage(string query)
    {
        using var client = Client(NewUid());
        var child = await ReadyChildAsync(client, BoardType.Cbse, 7);

        var response = await client.GetAsync(ChaptersOf(child, "mathematics", query));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("invalid-page", await response.ProblemCodeAsync());
    }

    [Fact]
    public async Task Get_AClassDocumentSchemaThisVersionDoesNotKnow_IsAServerError_NeverAnEmptyOrWrongList()
    {
        await ContentSeed.PutClassRawAsync(cosmos.Content, BoardType.Cbse, UnknownSchemaClass, ContentSeed.ManifestJson("class-manifest-v9", "cbse", UnknownSchemaClass, ClassSeven));
        using var client = Client(NewUid());
        var family = await RegisterAsync(client, BoardType.Cbse, UnknownSchemaClass);
        var child = family.Children.Single();

        var response = await client.GetAsync(ChaptersOf((family.FamilyId, child.ChildId), "english"));

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.DoesNotContain("Bottle of Dew", await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Get_WithoutAToken_Is401_AndACallerWhoNeverRegistered_Is404NotRegistered()
    {
        using var anonymous = factory.CreateClient();
        using var unregistered = Client(NewUid());

        var denied = await anonymous.GetAsync(ChaptersOf((Guid.NewGuid(), Guid.NewGuid()), "english"));
        var missing = await unregistered.GetAsync(ChaptersOf((Guid.NewGuid(), Guid.NewGuid()), "english"));

        Assert.Equal(HttpStatusCode.Unauthorized, denied.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Equal("not-registered", await missing.ProblemCodeAsync());
    }

    [Fact]
    public async Task Get_ASubjectIdLongerThanAnyRealOne_IsNotARoute()
    {
        using var client = Client(NewUid());
        var child = await ReadyChildAsync(client, BoardType.Cbse, 7);

        var response = await client.GetAsync(ChaptersOf(child, new string('a', 65)));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Get_PastThePerMinuteLimit_Is429_ForThatCallerOnly()
    {
        using var noisy = Client(NewUid());
        using var quiet = Client(NewUid());
        await RegisterAsync(quiet, BoardType.Cbse, 7);

        HttpStatusCode last = default;
        for (var n = 0; n < 40; n++)
        {
            last = (await noisy.GetAsync(ChaptersOf((Guid.NewGuid(), Guid.NewGuid()), "english"))).StatusCode;
        }

        Assert.Equal(HttpStatusCode.TooManyRequests, last);
        Assert.NotEqual(HttpStatusCode.TooManyRequests, (await quiet.GetAsync(ChaptersOf((Guid.NewGuid(), Guid.NewGuid()), "english"))).StatusCode);
    }

    [Fact]
    public async Task Get_EveryChapter_CarriesItsConceptCountsAndAction_AndTheProgressCountsConceptsAcrossTheSubject()
    {
        using var client = Client(NewUid());
        var child = await ReadyChildAsync(client, BoardType.Cbse, 7);
        await StartAsync(child, "gegp101", concepts: 3);
        await OpenedAsync(child, "gegp101", "c1", "c2", "c3");
        await CheckAsync(child, "gegp101", "c1", "c2", "c3");
        await StartAsync(child, "gegp102", concepts: 3);
        await OpenedAsync(child, "gegp102", "c1", "c2", "c3");

        var page = (await client.GetFromJsonAsync<JsonNode>(ChaptersOf(child, "mathematics")))!;

        Assert.Equal(
            [("checked", 1, 3, 3, "open-plan"), ("planned", 1, 0, 3, "continue"), ("not-started", 0, 0, 4, "plan")],
            page["items"]!.AsArray()
                .Select(item =>
                    (
                        (string)item!["state"]!,
                        (int)item["attemptCount"]!,
                        (int)item["conceptsChecked"]!,
                        (int)item["conceptCount"]!,
                        (string)item["action"]!
                    )
                )
        );
        AssertJson("""{ "conceptsChecked": 3, "conceptCount": 10, "chaptersComplete": 1, "chapterCount": 3 }""", page["progress"]!.ToJsonString());
    }

    [Fact]
    public async Task Get_AChapterWhoseManifestHasNoConceptCount_HasNone_AndTheProgressCountsOnlyTheConceptsItKnows()
    {
        using var client = Client(NewUid());
        var child = await ReadyChildAsync(client, BoardType.Cbse, 7);
        await StartAsync(child, "gepr101", concepts: 2);
        await CheckAsync(child, "gepr101", "c1");

        var page = (await client.GetFromJsonAsync<JsonNode>(ChaptersOf(child, "english")))!;

        Assert.Null(page["items"]![0]!["conceptCount"]);
        Assert.Equal((1, "continue"), ((int)page["items"]![0]!["conceptsChecked"]!, (string)page["items"]![0]!["action"]!));
        AssertJson("""{ "conceptsChecked": 0, "conceptCount": 0, "chaptersComplete": 0, "chapterCount": 2 }""", page["progress"]!.ToJsonString());
    }

    [Fact]
    public async Task Get_AChapterPlannedASecondTime_ShowsPlannedAgain_WithTwoAttempts()
    {
        using var client = Client(NewUid());
        var child = await ReadyChildAsync(client, BoardType.Cbse, 7);
        await StartAsync(child, "gepr101", concepts: 2);
        await CheckAsync(child, "gepr101");
        await StartAsync(child, "gepr101", concepts: 2);

        var first = (await client.GetFromJsonAsync<JsonNode>(ChaptersOf(child, "english")))!["items"]![0]!;

        Assert.Equal(("planned", 2, 0), ((string)first["state"]!, (int)first["attemptCount"]!, (int)first["conceptsChecked"]!));
    }

    [Fact]
    public async Task Get_AnotherChildsProgress_IsNeverShown()
    {
        using var client = Client(NewUid());
        var child = await ReadyChildAsync(client, BoardType.Cbse, 7);
        (Guid FamilyId, Guid ChildId) sibling = (child.FamilyId, Guid.NewGuid());
        (Guid FamilyId, Guid ChildId) stranger = (Guid.NewGuid(), Guid.NewGuid());
        foreach (var other in new[] { sibling, stranger })
        {
            await new SqlProbe(sql.ConnectionString).AddChildAsync(other.FamilyId, other.ChildId, 7);
            await StartAsync(other, "gepr101", concepts: 2);
        }

        var first = (await client.GetFromJsonAsync<JsonNode>(ChaptersOf(child, "english")))!["items"]![0]!;

        Assert.Equal("not-started", (string)first["state"]!);
    }

    [Fact]
    public async Task Get_WithAQuery_ListsTheChaptersWhoseNameContainsIt_AnyCase_KeepingTheirNumbers_AndTheProgressStaysWhole()
    {
        using var client = Client(NewUid());
        var child = await ReadyChildAsync(client, BoardType.Cbse, 7);
        await StartAsync(child, "gegp201", concepts: 2);

        var page = (await client.GetFromJsonAsync<JsonNode>(ChaptersOf(child, "mathematics", "?q=%20SHAPE")))!;

        Assert.Equal([("gegp201", 3)], page["items"]!.AsArray().Select(item => ((string)item!["chapterId"]!, (int)item["number"]!)));
        Assert.Equal((3, 10), ((int)page["progress"]!["chapterCount"]!, (int)page["progress"]!["conceptCount"]!));
    }

    [Fact]
    public async Task Get_AQueryThatMatchesNothing_IsAnEmptyPage()
    {
        using var client = Client(NewUid());
        var child = await ReadyChildAsync(client, BoardType.Cbse, 7);

        var page = (await client.GetFromJsonAsync<JsonNode>(ChaptersOf(child, "mathematics", "?q=zebra")))!;

        Assert.Empty(page["items"]!.AsArray());
        Assert.Null(page["nextCursor"]);
    }

    [Fact]
    public async Task Get_AQuery_IsPagedAfterTheFilter()
    {
        using var client = Client(NewUid());
        var child = await ReadyChildAsync(client, BoardType.Cbse, 7);

        var first = (await client.GetFromJsonAsync<JsonNode>(ChaptersOf(child, "mathematics", "?q=a&limit=1")))!;
        var cursor = first["nextCursor"]!.GetValue<string>();
        var second = (await client.GetFromJsonAsync<JsonNode>(ChaptersOf(child, "mathematics", $"?q=a&limit=1&cursor={Uri.EscapeDataString(cursor)}")))!;

        Assert.Equal(["gegp101"], first["items"]!.AsArray().Select(item => (string)item!["chapterId"]!));
        Assert.Equal(["gegp102"], second["items"]!.AsArray().Select(item => (string)item!["chapterId"]!));
    }

    [Fact]
    public async Task Get_AQueryLongerThan64Characters_Is400InvalidSearch()
    {
        using var client = Client(NewUid());
        var child = await ReadyChildAsync(client, BoardType.Cbse, 7);

        var response = await client.GetAsync(ChaptersOf(child, "mathematics", "?q=" + new string('a', 65)));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("invalid-search", await response.ProblemCodeAsync());
    }

    public void Dispose() => factory.Dispose();

    private ProgressSeed Seed => new(new SqlProbe(sql.ConnectionString));

    private async Task StartAsync((Guid FamilyId, Guid ChildId) child, string chapterId, int concepts)
    {
        await PlanSeed.PutAsync(cosmos.Content, BoardType.Cbse, 7, chapterId, concepts);
        await Seed.StartAsync(child.ChildId, chapterId, DateTimeOffset.UtcNow);
    }

    private Task OpenedAsync((Guid FamilyId, Guid ChildId) child, string chapterId, params string[] conceptIds) =>
        Seed.OpenedAsync(child.ChildId, chapterId, DateTimeOffset.UtcNow, conceptIds);

    private Task CheckAsync((Guid FamilyId, Guid ChildId) child, string chapterId) => CheckAsync(child, chapterId, "c1", "c2");

    private Task CheckAsync((Guid FamilyId, Guid ChildId) child, string chapterId, params string[] conceptIds) =>
        Seed.CheckAsync(child.ChildId, chapterId, DateTimeOffset.UtcNow, [.. conceptIds.Select((id, index) => (id, index % 2 == 0))]);

    private static Uri ChaptersOf((Guid FamilyId, Guid ChildId) child, string subjectId, string query = "") =>
        new($"/v1/children/{child.ChildId}/subjects/{subjectId}/chapters{query}", UriKind.Relative);

    private static async Task<string> ProblemTextAsync(HttpResponseMessage response)
    {
        var problem = (await response.Content.ReadFromJsonAsync<JsonNode>())!;

        return $"{problem["status"]}|{problem["title"]}|{problem["detail"]}|{problem["code"]}";
    }

    private static void AssertJson(string expected, string actual) =>
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(expected), JsonNode.Parse(actual)), $"Expected {expected}{Environment.NewLine}Actual {actual}");

    private HttpClient Client(string uid) => factory.CreateClient().WithBearer(TestTokens.Create(uid));

    private async Task<List<BlobItem>> WorkspaceBlobsAsync(Guid familyId)
    {
        var family = azurite.CreateBlobClient().GetBlobContainerClient(TestSettings.WorkspaceContainer);
        await family.CreateIfNotExistsAsync();

        return await family.GetBlobsAsync(BlobTraits.None, BlobStates.None, $"{familyId:D}/", CancellationToken.None).ToListAsync();
    }

    private static string NewUid() => $"uid-{Guid.NewGuid():N}";

    private async Task<(Guid FamilyId, Guid ChildId)> ReadyChildAsync(HttpClient client, BoardType board, int classLevel)
    {
        await ContentSeed.PutClassAsync(cosmos.Content, board, classLevel, ClassSeven);
        var family = await RegisterAsync(client, board, classLevel);
        var child = family.Children.Single();

        return (family.FamilyId, child.ChildId);
    }

    private static string Locked(string plaintext) => $"v1.{Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(plaintext))}.{Guid.NewGuid():N}";

    private static async Task<FamilyModel> RegisterAsync(HttpClient client, BoardType board, params int[] classes)
    {
        var body = new FamilyRegisterRequest
        {
            FamilyId = Guid.NewGuid(),
            Region = "Gujarat",
            Board = board,
            Language = "gu",
            ParentName = Locked("Meena Patel"),
            ParentEmail = Locked("meena@example.test"),
            RecoveryWrappedKey = Locked("recovery-key"),
            RecoverySalt = Locked("recovery-salt"),
            Consent = new ConsentModel { Accepted = true, NoticeVersion = "2026-09" },
            Children =
            [
                .. classes.Select(classLevel => new ChildSaveModel
                {
                    Name = Locked("Child"),
                    ClassLevel = classLevel,
                    BirthYear = Locked("2018"),
                    School = Locked("Sunrise School"),
                }),
            ],
        };

        var response = await client.RegisterAsync(body);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        return (await response.Content.ReadFromJsonAsync<FamilyModel>())!;
    }
}
