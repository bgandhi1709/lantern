using System.Net;
using Lantern.Core.Constants;
using Lantern.Core.Exceptions;
using Lantern.Core.Models;
using Lantern.Core.Repository;
using Lantern.Core.Service;
using Lantern.Core.Storage;
using Lantern.Repository.Documents;
using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.Caching.Memory;

namespace Lantern.Repository;

internal sealed class ContentRepository(Container content, IJsonService json, ContentLayout layout, IMemoryCache kept) : IContentRepository
{
    public Task<ClassManifest> ClassAsync(BoardType board, int classLevel, CancellationToken cancellationToken)
    {
        var classKey = layout.ClassKey(board, classLevel);

        return KeptAsync($"content:class:{classKey}", () => ReadClassAsync(classKey, cancellationToken));
    }

    public Task<IReadOnlyList<PlanConcept>> PlanAsync(BoardType board, int classLevel, string chapterId, CancellationToken cancellationToken)
    {
        var classKey = layout.ClassKey(board, classLevel);

        return KeptAsync($"content:plan:{classKey}/{chapterId}", () => ReadPlanAsync(classKey, chapterId, cancellationToken));
    }

    private async Task<T> KeptAsync<T>(string key, Func<Task<T>> read)
        where T : class
    {
        if (kept.TryGetValue(key, out T value))
        {
            return value;
        }

        value = await read();
        if (value is not null)
        {
            kept.Set(key, value);
        }

        return value;
    }

    private async Task<ClassManifest> ReadClassAsync(string classKey, CancellationToken cancellationToken)
    {
        using var response = await content.ReadItemStreamAsync(layout.ClassDocumentId(classKey), new PartitionKey(classKey), cancellationToken: cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            throw new LanternException(LanternErrorCode.ContentNotReady);
        }

        response.EnsureSuccessStatusCode();
        using var reader = new StreamReader(response.Content);
        var manifest =
            json.Deserialize<ClassDocument>(await reader.ReadToEndAsync(cancellationToken))?.Manifest
            ?? throw new InvalidOperationException($"The class document {classKey} has no manifest.");
        manifest.EnsureSchema(layout.ClassManifestSchema);

        return manifest.EnsureChaptersMatchCounts();
    }

    private async Task<IReadOnlyList<PlanConcept>> ReadPlanAsync(string classKey, string chapterId, CancellationToken cancellationToken)
    {
        var plan = await ReadAsync<PlanDocument>(layout.PlanDocumentId(chapterId), classKey, cancellationToken);
        if (plan is null)
        {
            return null;
        }

        var chapter =
            await ReadAsync<ChapterDocument>(layout.ChapterDocumentId(chapterId), classKey, cancellationToken)
            ?? throw new InvalidOperationException($"The Plan of {chapterId} has no refined Chapter.");
        var refined = (chapter.Refined?.Concepts ?? []).ToDictionary(concept => concept.Id);
        var questions = refined.Values
            .SelectMany(concept => concept.Qa.Select((qa, index) => (Id: layout.QuestionId(concept.Id, index + 1), Qa: qa)))
            .ToDictionary(entry => entry.Id, entry => entry.Qa);

        return
        [
            .. (plan.Plan?.Concepts ?? []).Select((concept, index) => Join(concept, index + 1, refined, questions, chapterId)),
        ];
    }

    private static PlanConcept Join(
        PlanConceptFile concept,
        int number,
        Dictionary<string, RefinedConceptFile> refined,
        Dictionary<string, QaFile> questions,
        string chapterId
    )
    {
        var source = refined.GetValueOrDefault(concept.ConceptId) ?? throw new InvalidOperationException($"The Plan of {chapterId} names a Concept its refined Chapter lacks.");

        return new PlanConcept
        {
            ConceptId = concept.ConceptId,
            Number = number,
            Name = source.Name,
            Summary = source.Summary,
            Explain = concept.Explain,
            HowTheBookShowsIt = concept.HowTheBookShowsIt,
            DoItTogether = concept.DoItTogether,
            WatchOut = concept.WatchOut,
            ParentNote = concept.ParentNote,
            QuickCheck = concept.QuickCheck,
            Recall =
            [
                .. concept.Recall.Select(id =>
                {
                    var qa = questions.GetValueOrDefault(id) ?? throw new InvalidOperationException($"The Plan of {chapterId} names a Recall question its refined Chapter lacks.");

                    return new RecallQuestion(qa.Q, qa.A, qa.Try);
                }),
            ],
            HasVideo = !string.IsNullOrEmpty(concept.Video),
        };
    }

    private async Task<T> ReadAsync<T>(string id, string classKey, CancellationToken cancellationToken)
        where T : class
    {
        using var response = await content.ReadItemStreamAsync(id, new PartitionKey(classKey), cancellationToken: cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        using var reader = new StreamReader(response.Content);

        return json.Deserialize<T>(await reader.ReadToEndAsync(cancellationToken));
    }
}
