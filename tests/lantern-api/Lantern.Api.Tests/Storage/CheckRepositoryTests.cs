using System.Text;
using System.Text.Json.Nodes;
using Lantern.Api.Tests.Infrastructure;
using Lantern.Core.Constants;
using Lantern.Core.Exceptions;
using Lantern.Core.Models;
using Lantern.Repository;
using Microsoft.Azure.Cosmos;

namespace Lantern.Api.Tests.Storage;

[Collection(ApiCollection.Name)]
public sealed class CheckRepositoryTests(CosmosFixture cosmos)
{
    private static readonly CheckPaper.CreatedSection Created = new()
    {
        Model = "claude-haiku-5-5",
        PromptVersion = "generate-check-1",
        Difficulty = CheckDifficulty.Standard,
        Questions =
        [
            new()
            {
                Number = 1,
                ConceptId = "ssc1-english-01-c1",
                Text = "Which letter does apple start with?",
                ExpectedAnswer = "A",
                SourceQaIds = ["ssc1-english-01-c1-q1"],
            },
        ],
    };

    private static readonly CheckPaper.AnsweredSection Answered = Answers("it starts with a");

    private static readonly CheckPaper.AssessedSection Assessed = new()
    {
        Model = "claude-haiku-5-5",
        Marks =
        [
            new()
            {
                QuestionNumber = 1,
                AssessedAs = CheckMark.Right,
                Confidence = CheckConfidence.High,
                Matched = "A",
                Note = "Names the letter.",
            },
        ],
        Score = new() { Right = 1, OutOf = 1 },
    };

    private static readonly CheckPaper.ReviewedSection Reviewed = new() { Overrides = [], Score = new() { Right = 1, OutOf = 1 } };

    private readonly Guid child = Guid.NewGuid();
    private readonly Guid check = Guid.NewGuid();

    private CheckRepository Repository => RepositoryOver(cosmos.Checks);

    [Fact]
    public async Task CreateAsync_ANewCheck_ReturnsItAndIsReadBackAtCreated()
    {
        var created = await Repository.CreateAsync(child, check, Created, CancellationToken.None);

        var paper = await Repository.GetAsync(child, check, CancellationToken.None);

        Assert.Equal((check, child, CheckStep.Created), (paper.CheckId, paper.ChildId, paper.Step));
        Assert.Equal(CheckStep.Created, created.Step);
        var question = Assert.Single(paper.Created.Questions);
        Assert.Equal(("Which letter does apple start with?", "A", "ssc1-english-01-c1-q1"), (question.Text, question.ExpectedAnswer, Assert.Single(question.SourceQaIds)));
        Assert.Equal(CheckDifficulty.Standard, paper.Created.Difficulty);
    }

    [Fact]
    public async Task EachStep_WrittenFromTheStepBefore_ReturnsItsStepAndReachesLocked()
    {
        await Repository.CreateAsync(child, check, Created, CancellationToken.None);
        var answered = await Repository.AnswerAsync(child, check, Answered, CancellationToken.None);
        var assessed = await Repository.AssessAsync(child, check, Assessed, CancellationToken.None);
        var locked = await Repository.LockAsync(child, check, Reviewed, CancellationToken.None);

        var paper = await Repository.GetAsync(child, check, CancellationToken.None);

        Assert.Equal((CheckStep.Answered, CheckStep.Assessed, CheckStep.Locked), (answered.Step, assessed.Step, locked.Step));
        Assert.Equal(CheckStep.Locked, paper.Step);
        Assert.Equal((AnswerKind.Voice, "it starts with a"), (Assert.Single(paper.Answered.Answers).Kind, paper.Answered.Answers[0].Transcript));
        Assert.Equal((CheckMark.Right, CheckConfidence.High), (Assert.Single(paper.Assessed.Marks).AssessedAs, paper.Assessed.Marks[0].Confidence));
        Assert.Equal((1, 1), (paper.Reviewed.Score.Right, paper.Reviewed.Score.OutOf));
    }

    [Fact]
    public async Task CreateAsync_Repeated_ChangesNothingAndReturnsTheFirst()
    {
        await Repository.CreateAsync(child, check, Created, CancellationToken.None);

        var repeated = await Repository.CreateAsync(child, check, new CheckPaper.CreatedSection { Model = "other" }, CancellationToken.None);

        Assert.Equal("claude-haiku-5-5", repeated.Created.Model);
        Assert.Equal("claude-haiku-5-5", (await Repository.GetAsync(child, check, CancellationToken.None)).Created.Model);
    }

    [Fact]
    public async Task AnswerAsync_Repeated_ChangesNothingAndReturnsTheFirstAnswers()
    {
        await Repository.CreateAsync(child, check, Created, CancellationToken.None);
        await Repository.AnswerAsync(child, check, Answered, CancellationToken.None);

        var repeated = await Repository.AnswerAsync(child, check, Answers("something else"), CancellationToken.None);

        Assert.Equal("it starts with a", repeated.Answered.Answers[0].Transcript);
        Assert.Equal("it starts with a", (await Repository.GetAsync(child, check, CancellationToken.None)).Answered.Answers[0].Transcript);
    }

    [Fact]
    public async Task LockAsync_Repeated_ChangesNothing()
    {
        await LockedCheckAsync();

        var repeated = await Repository.LockAsync(child, check, new CheckPaper.ReviewedSection { Score = new() { Right = 0, OutOf = 1 } }, CancellationToken.None);

        Assert.Equal(1, repeated.Reviewed.Score.Right);
        Assert.Equal(1, (await Repository.GetAsync(child, check, CancellationToken.None)).Reviewed.Score.Right);
    }

    [Fact]
    public async Task AssessAsync_BeforeTheAnswers_IsRefused()
    {
        await Repository.CreateAsync(child, check, Created, CancellationToken.None);

        var refused = await Assert.ThrowsAsync<LanternException>(() => Repository.AssessAsync(child, check, Assessed, CancellationToken.None));

        Assert.Equal(LanternErrorCode.CheckOutOfStep, refused.Code);
        Assert.Equal(CheckStep.Created, (await Repository.GetAsync(child, check, CancellationToken.None)).Step);
    }

    [Fact]
    public async Task LockAsync_BeforeTheAssessment_IsRefused()
    {
        await Repository.CreateAsync(child, check, Created, CancellationToken.None);
        await Repository.AnswerAsync(child, check, Answered, CancellationToken.None);

        var refused = await Assert.ThrowsAsync<LanternException>(() => Repository.LockAsync(child, check, Reviewed, CancellationToken.None));

        Assert.Equal(LanternErrorCode.CheckOutOfStep, refused.Code);
    }

    [Fact]
    public async Task AnEarlierStep_ToALockedCheck_IsRefusedAndChangesNothing()
    {
        await LockedCheckAsync();

        Func<Task>[] writes =
        [
            () => Repository.CreateAsync(child, check, Created, CancellationToken.None),
            () => Repository.AnswerAsync(child, check, Answers("again"), CancellationToken.None),
            () => Repository.AssessAsync(child, check, Assessed, CancellationToken.None),
        ];

        foreach (var write in writes)
        {
            Assert.Equal(LanternErrorCode.CheckOutOfStep, (await Assert.ThrowsAsync<LanternException>(write)).Code);
        }

        var paper = await Repository.GetAsync(child, check, CancellationToken.None);
        Assert.Equal((CheckStep.Locked, "it starts with a"), (paper.Step, paper.Answered.Answers[0].Transcript));
    }

    [Fact]
    public async Task AnswerAsync_WhenAnotherWriterMovedTheDocumentAfterItsRead_IsRefusedByTheETag()
    {
        await Repository.CreateAsync(child, check, Created, CancellationToken.None);
        using var racing = new CosmosClient(
            cosmos.Endpoint,
            CosmosFixture.EmulatorKey,
            new CosmosClientOptions
            {
                ConnectionMode = ConnectionMode.Gateway,
                LimitToEndpoint = true,
                CustomHandlers = { new WriteFirstOnReplace(() => AnswerBehindTheRepositoryAsync("the other writer")) },
            }
        );

        var refused = await Assert.ThrowsAsync<LanternException>(() =>
            RepositoryOver(racing.GetContainer(TestSettings.CosmosDatabase, TestSettings.CosmosChecksContainer))
                .AnswerAsync(child, check, Answers("late"), CancellationToken.None)
        );

        Assert.Equal(LanternErrorCode.CheckOutOfStep, refused.Code);
        Assert.Equal("the other writer", (await Repository.GetAsync(child, check, CancellationToken.None)).Answered.Answers[0].Transcript);
    }

    [Fact]
    public async Task AnswerAsync_TwoWritersAtOnce_LeaveOneWritersAnswersAndNeitherReturnsTheOther()
    {
        await Repository.CreateAsync(child, check, Created, CancellationToken.None);

        var outcomes = await Task.WhenAll(
            Outcome(Repository.AnswerAsync(child, check, Answers("first"), CancellationToken.None)),
            Outcome(Repository.AnswerAsync(child, check, Answers("second"), CancellationToken.None))
        );

        var stored = (await Repository.GetAsync(child, check, CancellationToken.None)).Answered.Answers[0].Transcript;
        Assert.True(stored is "first" or "second", stored);
        Assert.All(outcomes.Where(outcome => outcome is not null), outcome => Assert.Equal(stored, outcome));
    }

    [Fact]
    public async Task GetAsync_InAnotherChildsPartition_IsNotFound()
    {
        await Repository.CreateAsync(child, check, Created, CancellationToken.None);

        var missing = await Assert.ThrowsAsync<LanternException>(() => Repository.GetAsync(Guid.NewGuid(), check, CancellationToken.None));

        Assert.Equal(LanternErrorCode.CheckNotFound, missing.Code);
    }

    [Fact]
    public async Task AnswerAsync_InAnotherChildsPartition_IsNotFoundAndChangesNothing()
    {
        await Repository.CreateAsync(child, check, Created, CancellationToken.None);

        var missing = await Assert.ThrowsAsync<LanternException>(() => Repository.AnswerAsync(Guid.NewGuid(), check, Answered, CancellationToken.None));

        Assert.Equal(LanternErrorCode.CheckNotFound, missing.Code);
        Assert.Equal(CheckStep.Created, (await Repository.GetAsync(child, check, CancellationToken.None)).Step);
    }

    private static CheckRepository RepositoryOver(Container container) => new(container, TestServices.Json, TestServices.Layout, TestServices.Mapper);

    private static CheckPaper.AnsweredSection Answers(string transcript) =>
        new() { Answers = [new() { QuestionNumber = 1, Kind = AnswerKind.Voice, Transcript = transcript }] };

    private static async Task<string> Outcome(Task<CheckPaper> write)
    {
        try
        {
            return (await write).Answered.Answers[0].Transcript;
        }
        catch (LanternException refused) when (refused.Code == LanternErrorCode.CheckOutOfStep)
        {
            return null;
        }
    }

    private async Task LockedCheckAsync()
    {
        await Repository.CreateAsync(child, check, Created, CancellationToken.None);
        await Repository.AnswerAsync(child, check, Answered, CancellationToken.None);
        await Repository.AssessAsync(child, check, Assessed, CancellationToken.None);
        await Repository.LockAsync(child, check, Reviewed, CancellationToken.None);
    }

    private async Task AnswerBehindTheRepositoryAsync(string transcript)
    {
        var id = TestServices.Layout.CheckDocumentId(check);
        var partition = new PartitionKey(child.ToString());
        using var read = await cosmos.Checks.ReadItemStreamAsync(id, partition);
        var document = (await JsonNode.ParseAsync(read.Content))!;
        document["answered"] = JsonNode.Parse(TestServices.Json.Serialize(Answers(transcript)));
        using var body = new MemoryStream(Encoding.UTF8.GetBytes(document.ToJsonString()));
        using var written = await cosmos.Checks.ReplaceItemStreamAsync(body, id, partition);
        written.EnsureSuccessStatusCode();
    }

    private sealed class WriteFirstOnReplace(Func<Task> otherWrite) : RequestHandler
    {
        private bool written;

        public override async Task<ResponseMessage> SendAsync(RequestMessage request, CancellationToken cancellationToken)
        {
            if (request.Method == HttpMethod.Put && !written)
            {
                written = true;
                await otherWrite();
            }

            return await base.SendAsync(request, cancellationToken);
        }
    }
}
