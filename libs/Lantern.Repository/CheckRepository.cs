using System.Net;
using System.Text;
using Lantern.Core.Constants;
using Lantern.Core.Exceptions;
using Lantern.Core.Models;
using Lantern.Core.Repository;
using Lantern.Core.Service;
using Lantern.Core.Storage;
using Lantern.Repository.Documents;
using MapsterMapper;
using Microsoft.Azure.Cosmos;

namespace Lantern.Repository;

internal sealed class CheckRepository(Container checks, IJsonService json, ContentLayout layout, IMapper mapper) : ICheckRepository
{
    public async Task<CheckPaper> GetAsync(Guid childId, Guid checkId, CancellationToken cancellationToken) =>
        mapper.Map<CheckPaper>((await ReadAsync(childId, checkId, cancellationToken)).Document);

    public async Task<CheckPaper> CreateAsync(Guid childId, Guid checkId, CheckPaper.CreatedSection created, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(created);
        var document = new CheckDocument
        {
            Id = layout.CheckDocumentId(checkId),
            ChildId = childId,
            CheckId = checkId,
            Created = created,
        };

        using var body = Serialized(document);
        using var response = await checks.CreateItemStreamAsync(body, Partition(childId), cancellationToken: cancellationToken);
        if (response.StatusCode == HttpStatusCode.Conflict)
        {
            return Unchanged(await GetAsync(childId, checkId, cancellationToken), CheckStep.Created);
        }

        response.EnsureSuccessStatusCode();

        return mapper.Map<CheckPaper>(document);
    }

    public Task<CheckPaper> AnswerAsync(Guid childId, Guid checkId, CheckPaper.AnsweredSection answered, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(answered);

        return AdvanceAsync(childId, checkId, CheckStep.Answered, document => document.Answered = answered, cancellationToken);
    }

    public Task<CheckPaper> AssessAsync(Guid childId, Guid checkId, CheckPaper.AssessedSection assessed, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(assessed);

        return AdvanceAsync(childId, checkId, CheckStep.Assessed, document => document.Assessed = assessed, cancellationToken);
    }

    public Task<CheckPaper> LockAsync(Guid childId, Guid checkId, CheckPaper.ReviewedSection reviewed, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(reviewed);

        return AdvanceAsync(childId, checkId, CheckStep.Locked, document => document.Reviewed = reviewed, cancellationToken);
    }

    private static PartitionKey Partition(Guid childId) => new(childId.ToString());

    private static CheckPaper Unchanged(CheckPaper paper, CheckStep step) => paper.Step == step ? paper : throw new LanternException(LanternErrorCode.CheckOutOfStep);

    private async Task<CheckPaper> AdvanceAsync(Guid childId, Guid checkId, CheckStep to, Action<CheckDocument> write, CancellationToken cancellationToken)
    {
        var stored = await ReadAsync(childId, checkId, cancellationToken);
        var paper = mapper.Map<CheckPaper>(stored.Document);
        if (paper.Step != to - 1)
        {
            return Unchanged(paper, to);
        }

        write(stored.Document);
        using var body = Serialized(stored.Document);
        using var response = await checks.ReplaceItemStreamAsync(
            body,
            stored.Document.Id,
            Partition(childId),
            new ItemRequestOptions { IfMatchEtag = stored.ETag },
            cancellationToken
        );
        if (response.StatusCode == HttpStatusCode.PreconditionFailed)
        {
            throw new LanternException(LanternErrorCode.CheckOutOfStep);
        }

        response.EnsureSuccessStatusCode();

        return mapper.Map<CheckPaper>(stored.Document);
    }

    private async Task<StoredDocument<CheckDocument>> ReadAsync(Guid childId, Guid checkId, CancellationToken cancellationToken) =>
        await checks.ReadDocumentAsync<CheckDocument>(layout.CheckDocumentId(checkId), Partition(childId), json, cancellationToken)
        ?? throw new LanternException(LanternErrorCode.CheckNotFound);

    private MemoryStream Serialized(CheckDocument document) => new(Encoding.UTF8.GetBytes(json.Serialize(document)));
}
