using System.Net;
using System.Net.Http.Json;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Lantern.Api.Models;
using Lantern.Api.Services;
using Lantern.Core.Actions;
using Lantern.Core.Constants;
using Lantern.Repository.Entities;
using Lantern.Api.Tests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace Lantern.Api.Tests.Controllers;

[Collection(ApiCollection.Name)]
public sealed class ChildrenTests(AzuriteFixture azurite, SqlFixture sql) : IDisposable
{
    private static readonly int Year = DateTime.UtcNow.Year;

    private readonly LanternApiFactory factory = new(azurite.ConnectionString, sql.ConnectionString);

    private BlobContainerClient Blobs => azurite.CreateBlobClient().GetBlobContainerClient("family");

    private SqlProbe Sql => new(sql.ConnectionString);

    private PendingActionResender Resender => factory.Services.GetRequiredService<PendingActionResender>();

    private IReadOnlyList<ActionMessage> Removals => [.. factory.Sender.Sent.Where(m => m.Type == ActionType.RemoveWorkspace)];

    // ---- add ----

    [Fact]
    public async Task Add_Valid_Returns201_ListsItAfterTheOthers_AndRecordsNoAction()
    {
        using var client = await RegisteredAsync();
        var id = Guid.NewGuid();
        var sentBefore = factory.Sender.Sent.Count;

        var response = await client.PostAsJsonAsync(ApiClientExtensions.Children, NewChild(id, "Kavya", 4, "Green School"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(ApiClientExtensions.Child(id), response.Headers.Location);
        var created = await response.Content.ReadFromJsonAsync<ChildModel>();
        Assert.Equal((id, "Kavya", "Green School", 4), (created!.ChildId, created.Name, created.School, created.ClassLevel));
        var after = await MeAsync(client);
        Assert.Equal(["Aarav", "Diya", "Kavya"], after.Children.Select(c => c.Name));
        Assert.Equal(sentBefore, factory.Sender.Sent.Count);
        var prefix = after.FamilyId.ToString("N");
        Assert.Empty(await Sql.RowsAsync<ActionEntity>(r => r.ActionId.StartsWith(prefix)));
    }

    [Fact]
    public async Task Add_SameChildIdTwice_Returns200AndAddsOne()
    {
        using var client = await RegisteredAsync();
        var id = Guid.NewGuid();
        await client.PostAsJsonAsync(ApiClientExtensions.Children, NewChild(id, "Kavya"));

        var again = await client.PostAsJsonAsync(ApiClientExtensions.Children, NewChild(id, "Kavya"));

        Assert.Equal(HttpStatusCode.OK, again.StatusCode);
        Assert.Equal(3, (await MeAsync(client)).Children.Count);
    }

    [Fact]
    public async Task Add_SameChildIdFiveTimesAtOnce_OneIs201_TheRestAre200_AndOneChildIsAdded()
    {
        using var client = await RegisteredAsync();
        var id = Guid.NewGuid();

        var responses = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => client.PostAsJsonAsync(ApiClientExtensions.Children, NewChild(id, "Kavya"))));

        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.Created], responses.Select(response => response.StatusCode).Order());
        Assert.Equal(3, (await MeAsync(client)).Children.Count);
    }

    [Fact]
    public async Task Add_TwinsWithTheSameName_AreTwoChildren()
    {
        using var client = await RegisteredAsync();

        await client.PostAsJsonAsync(ApiClientExtensions.Children, NewChild(Guid.NewGuid(), "Aarav"));

        Assert.Equal(["Aarav", "Diya", "Aarav"], (await MeAsync(client)).Children.Select(c => c.Name));
    }

    [Fact]
    public async Task Add_SeventhChild_Returns409()
    {
        using var client = await RegisteredAsync();
        foreach (var n in Enumerable.Range(0, 4))
        {
            Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync(ApiClientExtensions.Children, NewChild(Guid.NewGuid(), $"C{n}"))).StatusCode);
        }
        var seventh = Guid.NewGuid();

        var response = await client.PostAsJsonAsync(ApiClientExtensions.Children, NewChild(seventh, "Extra"));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("child-limit-reached", await response.ProblemCodeAsync());
        Assert.Equal(6, (await MeAsync(client)).Children.Count);
    }

    [Fact]
    public async Task Add_TenAtOnceAtFive_NeverPassesSix()
    {
        using var client = await RegisteredAsync();
        for (var n = 0; n < 3; n++)
        {
            await client.PostAsJsonAsync(ApiClientExtensions.Children, NewChild(Guid.NewGuid(), $"C{n}"));
        }

        var responses = await Task.WhenAll(
            Enumerable.Range(0, 10).Select(n => client.PostAsJsonAsync(ApiClientExtensions.Children, NewChild(Guid.NewGuid(), $"R{n}")))
        );

        Assert.Equal(1, responses.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.All(responses.Where(r => r.StatusCode != HttpStatusCode.Created), r => Assert.Equal(HttpStatusCode.Conflict, r.StatusCode));
        Assert.Equal(6, (await MeAsync(client)).Children.Count);
    }

    [Theory]
    [InlineData("class-zero")]
    [InlineData("class-eleven")]
    [InlineData("empty-name")]
    [InlineData("overlong-name")]
    [InlineData("empty-birth-year")]
    [InlineData("overlong-school")]
    [InlineData("empty-child-id")]
    public async Task Add_InvalidBody_Returns400AndStoresNothing(string scenario)
    {
        using var client = await RegisteredAsync();
        var body = NewChild(Guid.NewGuid(), "Kavya");
        switch (scenario)
        {
            case "class-zero": body.ClassLevel = 0; break;
            case "class-eleven": body.ClassLevel = 11; break;
            case "empty-name": body.Name = ""; break;
            case "overlong-name": body.Name = new string('x', 401); break;
            case "empty-birth-year": body.BirthYear = ""; break;
            case "overlong-school": body.School = new string('x', 401); break;
            case "empty-child-id": body.ChildId = Guid.Empty; break;
        }

        var response = await client.PostAsJsonAsync(ApiClientExtensions.Children, body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(2, (await MeAsync(client)).Children.Count);
    }

    [Fact]
    public async Task Add_WithoutToken_Returns401_AndUnregistered_Returns404()
    {
        using var anonymous = factory.CreateClient();
        using var unregistered = factory.CreateClient().WithBearer(TestTokens.Create(NewUid()));

        var denied = await anonymous.PostAsJsonAsync(ApiClientExtensions.Children, NewChild(Guid.NewGuid(), "Kavya"));
        var missing = await unregistered.PostAsJsonAsync(ApiClientExtensions.Children, NewChild(Guid.NewGuid(), "Kavya"));

        Assert.Equal(HttpStatusCode.Unauthorized, denied.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Equal("not-registered", await missing.ProblemCodeAsync());
    }

    [Fact]
    public async Task Add_StoredRow_HoldsExactlyTheLockedValuesTheClientSent()
    {
        using var client = await RegisteredAsync();
        var body = NewChild(Guid.NewGuid(), $"locked-name-{Guid.NewGuid():N}", 3, $"locked-school-{Guid.NewGuid():N}");

        await client.PostAsJsonAsync(ApiClientExtensions.Children, body);

        var row = await ChildRowAsync((await MeAsync(client)).FamilyId, body.ChildId);
        Assert.Equal(body.Name, row.Name);
        Assert.Equal(body.School, row.School);
        Assert.Equal(body.BirthYear, row.BirthYear);
    }

    [Fact]
    public async Task Add_AnSscFamilysChild_AboveClassFive_Returns400ClassNotAvailable()
    {
        using var client = await RegisteredAsync(BoardType.Ssc);
        var id = Guid.NewGuid();

        var six = await client.PostAsJsonAsync(ApiClientExtensions.Children, NewChild(id, "Kavya", 6));
        var five = await client.PostAsJsonAsync(ApiClientExtensions.Children, NewChild(Guid.NewGuid(), "Kavya", 5));

        Assert.Equal(HttpStatusCode.BadRequest, six.StatusCode);
        Assert.Equal("class-not-available", await six.ProblemCodeAsync());
        Assert.Equal(HttpStatusCode.Created, five.StatusCode);
        Assert.Equal(3, (await MeAsync(client)).Children.Count);
    }

    [Fact]
    public async Task Add_ChildIdOfAChildBeingDeleted_Returns409()
    {
        using var client = await RegisteredAsync();
        var first = (await MeAsync(client)).Children[0];
        await client.DeleteChildAsync(first.ChildId);

        var response = await client.PostAsJsonAsync(ApiClientExtensions.Children, NewChild(first.ChildId, "Again"));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("child-deleting", await response.ProblemCodeAsync());
    }

    [Fact]
    public async Task Add_AnIdAnotherFamilysChildHas_Is409ChildIdTaken()
    {
        using var owner = await RegisteredAsync();
        using var other = await RegisteredAsync();
        var taken = (await MeAsync(owner)).Children[0].ChildId;

        var response = await other.PostAsJsonAsync(ApiClientExtensions.Children, NewChild(taken, "Copy"));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("child-id-taken", await response.ProblemCodeAsync());
    }

    [Fact]
    public async Task Add_AfterADelete_FreesTheSlotAtOnce()
    {
        using var client = await RegisteredAsync();
        foreach (var n in Enumerable.Range(0, 4))
        {
            await client.PostAsJsonAsync(ApiClientExtensions.Children, NewChild(Guid.NewGuid(), $"C{n}"));
        }
        await client.DeleteChildAsync((await MeAsync(client)).Children[0].ChildId);

        var response = await client.PostAsJsonAsync(ApiClientExtensions.Children, NewChild(Guid.NewGuid(), "Fresh"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("Fresh", (await MeAsync(client)).Children[^1].Name);
    }

    // ---- edit ----

    [Fact]
    public async Task Edit_ChangesNameSchoolAndBirthYear_NotTheClass()
    {
        using var client = await RegisteredAsync();
        var child = (await MeAsync(client)).Children[0];

        var response = await client.PutAsJsonAsync(
            ApiClientExtensions.Child(child.ChildId),
            new { Name = "Aarav K", School = "New School", BirthYear = "locked-7", ClassLevel = 9 }
        );

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var now = (await MeAsync(client)).Children[0];
        Assert.Equal(("Aarav K", "New School", "locked-7", child.ClassLevel), (now.Name, now.School, now.BirthYear, now.ClassLevel));
    }

    [Fact]
    public async Task Edit_WithoutASchool_Returns400_AndStoresTheLockedValuesAsSentWhenGiven()
    {
        using var client = await RegisteredAsync();
        var me = await MeAsync(client);
        var child = me.Children[0];
        var name = $"renamed-{Guid.NewGuid():N}";

        var missing = await client.PutAsJsonAsync(ApiClientExtensions.Child(child.ChildId), new { Name = name, BirthYear = child.BirthYear });
        var given = await client.PutAsJsonAsync(ApiClientExtensions.Child(child.ChildId), new { Name = name, School = "locked-empty-school", BirthYear = child.BirthYear });

        Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
        Assert.Equal(HttpStatusCode.OK, given.StatusCode);
        var row = await ChildRowAsync(me.FamilyId, child.ChildId);
        Assert.Equal(name, row.Name);
        Assert.Equal("locked-empty-school", row.School);
    }

    [Fact]
    public async Task Edit_AnotherFamilysChild_Returns404AndChangesNothing()
    {
        using var mine = await RegisteredAsync();
        using var theirs = await RegisteredAsync();
        var theirChild = (await MeAsync(theirs)).Children[0];

        var response = await mine.PutAsJsonAsync(
            ApiClientExtensions.Child(theirChild.ChildId),
            new { Name = "Hijacked", School = "s", BirthYear = theirChild.BirthYear }
        );

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("child-not-found", await response.ProblemCodeAsync());
        Assert.Equal("Aarav", (await MeAsync(theirs)).Children[0].Name);
    }

    [Fact]
    public async Task Edit_UnknownDeletingOrInvalid_IsRefused()
    {
        using var client = await RegisteredAsync();
        var children = (await MeAsync(client)).Children;
        await client.DeleteChildAsync(children[1].ChildId);

        var unknown = await client.PutAsJsonAsync(ApiClientExtensions.Child(Guid.NewGuid()), new { Name = "X", School = "s", BirthYear = "y" });
        var deleting = await client.PutAsJsonAsync(ApiClientExtensions.Child(children[1].ChildId), new { Name = "X", School = "s", BirthYear = "y" });
        var badYear = await client.PutAsJsonAsync(ApiClientExtensions.Child(children[0].ChildId), new { Name = "X", School = "s", BirthYear = "" });
        var badName = await client.PutAsJsonAsync(ApiClientExtensions.Child(children[0].ChildId), new { Name = "", School = "s", BirthYear = "y" });

        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, deleting.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, badYear.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, badName.StatusCode);
        Assert.Equal("Aarav", (await MeAsync(client)).Children[0].Name);
    }

    [Fact]
    public async Task Edit_WithoutToken_Returns401_AndUnregistered_Returns404()
    {
        using var anonymous = factory.CreateClient();
        using var unregistered = factory.CreateClient().WithBearer(TestTokens.Create(NewUid()));
        var body = new { Name = "X", School = "s", BirthYear = "y" };

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.PutAsJsonAsync(ApiClientExtensions.Child(Guid.NewGuid()), body)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await unregistered.PutAsJsonAsync(ApiClientExtensions.Child(Guid.NewGuid()), body)).StatusCode);
    }

    // ---- delete ----

    [Fact]
    public async Task Delete_Returns202_HidesTheChildAtOnce_AndSendsOneRemoval()
    {
        using var client = await RegisteredAsync();
        var me = await MeAsync(client);
        var (gone, kept) = (me.Children[0], me.Children[1]);

        var response = await client.DeleteChildAsync(gone.ChildId);

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.Equal([kept.ChildId], (await MeAsync(client)).Children.Select(c => c.ChildId));
        var message = Assert.Single(Removals);
        Assert.Equal(ActionType.RemoveWorkspace, message.Type);
        Assert.Single(await LedgerAsync(me.FamilyId));
    }

    [Fact]
    public async Task Delete_Repeated_Returns202_AndSendsAgain()
    {
        using var client = await RegisteredAsync();
        var child = (await MeAsync(client)).Children[0];
        var proof = await client.ProofAsync(new { operation = "delete-child", target = child.ChildId });

        var first = await client.DeleteChildAsync(child.ChildId, proof);
        var second = await client.DeleteChildAsync(child.ChildId, proof);

        Assert.Equal(HttpStatusCode.Accepted, first.StatusCode);
        Assert.Equal(HttpStatusCode.Accepted, second.StatusCode);
        Assert.Equal(2, Removals.Count);
    }

    [Fact]
    public async Task Delete_AnotherFamilysChild_Returns404_SendsNothingAndTouchesNothingOfIt()
    {
        using var mine = await RegisteredAsync();
        using var theirs = await RegisteredAsync();
        var theirFamily = await MeAsync(theirs);
        var theirChild = theirFamily.Children[0];

        var response = await mine.DeleteChildAsync(theirChild.ChildId);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("child-not-found", await response.ProblemCodeAsync());
        Assert.Empty(Removals);
        Assert.Equal(2, (await MeAsync(theirs)).Children.Count);
        Assert.Empty(await LedgerAsync(theirFamily.FamilyId));
        Assert.Equal("Active", (await ChildRowAsync(theirFamily.FamilyId, theirChild.ChildId)).Status);
    }

    [Fact]
    public async Task Delete_UnknownChild_UnregisteredCaller_AndNoToken_AreRefused()
    {
        using var client = await RegisteredAsync();
        using var unregistered = factory.CreateClient().WithBearer(TestTokens.Create(NewUid()));
        using var anonymous = factory.CreateClient();

        Assert.Equal(HttpStatusCode.NotFound, (await client.DeleteChildAsync(Guid.NewGuid())).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await unregistered.DeleteChildAsync(Guid.NewGuid())).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.DeleteChildAsync(Guid.NewGuid())).StatusCode);
        Assert.Equal(2, (await MeAsync(client)).Children.Count);
        Assert.Empty(Removals);
    }

    [Fact]
    public async Task Delete_EveryChild_LeavesAnEmptyFamily_ThatCanAddAgain()
    {
        using var client = await RegisteredAsync();
        foreach (var child in (await MeAsync(client)).Children)
        {
            Assert.Equal(HttpStatusCode.Accepted, (await client.DeleteChildAsync(child.ChildId)).StatusCode);
        }

        Assert.Empty((await MeAsync(client)).Children);
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync(ApiClientExtensions.Children, NewChild(Guid.NewGuid(), "Fresh"))).StatusCode);
    }

    [Fact]
    public async Task Delete_WhenTheQueueIsDown_StillReturns202_AndTheStartupPassSendsItAgain()
    {
        using var client = await RegisteredAsync();
        var me = await MeAsync(client);
        var child = me.Children[0];
        factory.Sender.Down = true;

        var response = await client.DeleteChildAsync(child.ChildId);

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.Empty(Removals);
        Assert.Single(await LedgerAsync(me.FamilyId));
        Assert.Single((await MeAsync(client)).Children);

        factory.Sender.Down = false;
        await AgeLedgerAsync(me.FamilyId);
        await Resender.RunOnceAsync(CancellationToken.None);

        Assert.Single(Removals);
    }

    [Fact]
    public async Task StartupPass_LeavesAnActionSentMomentsAgoAlone()
    {
        using var client = await RegisteredAsync();
        var me = await MeAsync(client);
        await client.DeleteChildAsync(me.Children[0].ChildId);

        await Resender.RunOnceAsync(CancellationToken.None);

        Assert.Single(Removals);
    }

    // ---- cross-cutting ----

    [Fact]
    public async Task Add_OversizedBody_IsRefusedBeforeItIsRead()
    {
        using var client = await RegisteredAsync();
        var body = NewChild(Guid.NewGuid(), "Kavya", 1, new string('x', 5000));

        var response = await client.PostAsJsonAsync(ApiClientExtensions.Children, body);

        Assert.True(response.StatusCode is HttpStatusCode.RequestEntityTooLarge or HttpStatusCode.BadRequest);
        Assert.Equal(2, (await MeAsync(client)).Children.Count);
    }


    [Fact]
    public async Task Children_PastThePerMinuteLimit_Get429_ForThatCallerOnly()
    {
        using var noisy = await RegisteredAsync();
        using var quiet = await RegisteredAsync();

        HttpStatusCode last = default;
        for (var n = 0; n < 40; n++)
        {
            last = (await noisy.DeleteChildAsync(Guid.NewGuid(), "not-a-proof")).StatusCode;
        }

        Assert.Equal(HttpStatusCode.TooManyRequests, last);
        Assert.Equal(HttpStatusCode.Forbidden, (await quiet.DeleteChildAsync(Guid.NewGuid(), "not-a-proof")).StatusCode);
    }

    [Fact]
    public async Task Requests_NeverLogLockedChildValues()
    {
        using var client = await RegisteredAsync();
        var name = $"Child-{Guid.NewGuid():N}";
        var school = $"School-{Guid.NewGuid():N}";
        var id = Guid.NewGuid();

        await client.PostAsJsonAsync(ApiClientExtensions.Children, NewChild(id, name, 2, school));
        await client.PutAsJsonAsync(ApiClientExtensions.Child(id), new { Name = name + "x", School = school + "x", BirthYear = "y" });
        await client.DeleteChildAsync(id);

        Assert.NotEmpty(factory.Logs.Entries);
        Assert.DoesNotContain(factory.Logs.Entries, e => e.Contains(name, StringComparison.Ordinal) || e.Contains(school, StringComparison.Ordinal));
    }

    // ---- helpers ----

    private async Task<HttpClient> RegisteredAsync(BoardType board = BoardType.Cbse)
    {
        var client = factory.CreateClient().WithBearer(TestTokens.Create(NewUid()));
        Assert.Equal(HttpStatusCode.Created, (await client.RegisterAsync(RegisterBody(board))).StatusCode);

        return client;
    }

    private static async Task<FamilyModel> MeAsync(HttpClient client) =>
        (await client.GetFromJsonAsync<FamilyModel>(ApiClientExtensions.Me))!;

    private async Task<List<string>> BlobNamesAsync(string prefix) =>
    await Blobs
        .GetBlobsAsync(BlobTraits.None, BlobStates.None, prefix, CancellationToken.None)
        .Select(blob => blob.Name)
        .ToListAsync();

    private async Task<ChildEntity> ChildRowAsync(Guid familyId, Guid childId) =>
        Assert.Single(await Sql.RowsAsync<ChildEntity>(row => row.FamilyId == familyId && row.ChildId == childId));

    private async Task<List<ActionEntity>> LedgerAsync(Guid familyId)
    {
        var prefix = $"{familyId:N}_";

        return await Sql.RowsAsync<ActionEntity>(r => r.ActionType == nameof(ActionType.RemoveWorkspace) && r.ActionId.StartsWith(prefix));
    }

    private async Task AgeLedgerAsync(Guid familyId)
    {
        var prefix = $"{familyId:N}_";
        var aged = DateTimeOffset.UtcNow.AddMinutes(-10);
        await Sql.ExecuteAsync($"UPDATE ActionLedger SET LastSentAt = {aged} WHERE ActionType = 'RemoveWorkspace' AND ActionId LIKE {prefix + "%"}");
    }

    private static ChildAddModel NewChild(Guid id, string name, int classLevel = 1, string school = "locked-school") =>
        new() { ChildId = id, Name = name, ClassLevel = classLevel, BirthYear = $"locked-{Year - 8}", School = school };

    // The server never reads locked values, so the tests send short opaque strings.
    private static FamilyRegisterRequest RegisterBody(BoardType board) =>
        new()
        {
            FamilyId = Guid.NewGuid(),
            Region = "Gujarat",
            Board = board,
            Language = "gu",
            ParentName = "locked-parent-name",
            ParentEmail = "locked-parent-email",
            RecoveryWrappedKey = "locked-recovery-key",
            RecoverySalt = "salt-2",
            Consent = new ConsentModel { Accepted = true, NoticeVersion = "2026-09" },
            Children =
            [
                new ChildSaveModel { Name = "Aarav", ClassLevel = 5, BirthYear = $"locked-{Year - 10}", School = "locked-school" },
                new ChildSaveModel { Name = "Diya", ClassLevel = 3, BirthYear = $"locked-{Year - 8}", School = "locked-school" },
            ],
        };

    private static string NewUid() => $"uid-{Guid.NewGuid():N}";

    public void Dispose() => factory.Dispose();
}
