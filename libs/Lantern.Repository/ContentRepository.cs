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
using Microsoft.Extensions.Primitives;

namespace Lantern.Repository;

internal sealed class ContentRepository(Container content, IJsonService json, ContentLayout layout, IMemoryCache kept, TimeSpan keptWhileUnused) : IContentRepository
{
    public const string CacheKey = "content";

    private const int PlansKeptPerClassDivisor = 2;

    public async Task<ClassManifest> ClassAsync(Guid familyId, BoardType board, int classLevel, CancellationToken cancellationToken)
    {
        var classKey = layout.ClassKey(board, classLevel);
        var key = $"{FamilyKey(familyId)}:class:{classKey}";
        var family = FamilyOf(familyId);
        if (kept.TryGetValue(key, out ClassManifest manifest))
        {
            return manifest;
        }

        manifest = await ReadClassAsync(classKey, cancellationToken);
        kept.Set(key, manifest, EntryFor(family));

        return manifest;
    }

    public async Task<IReadOnlyList<ChapterPlan.PlanConcept>> PlanAsync(Guid familyId, BoardType board, int classLevel, string chapterId, CancellationToken cancellationToken)
    {
        var classKey = layout.ClassKey(board, classLevel);
        var key = $"{FamilyKey(familyId)}:plan:{classKey}/{chapterId}";
        var family = FamilyOf(familyId);
        if (kept.TryGetValue(key, out IReadOnlyList<ChapterPlan.PlanConcept> plan))
        {
            family.Touch(classKey, key);
            return plan;
        }

        plan = await ReadPlanAsync(classKey, chapterId, cancellationToken);
        var manifest = await ClassAsync(familyId, board, classLevel, cancellationToken);
        var limit = Math.Max(1, manifest.Subjects.Sum(subject => subject.ChapterCount) / PlansKeptPerClassDivisor);
        var entry = EntryFor(family);
        entry.RegisterPostEvictionCallback((_, _, reason, _) =>
        {
            if (reason != EvictionReason.Replaced)
            {
                family.Drop(classKey, key);
            }
        });
        kept.Set(key, plan, entry);
        foreach (var evicted in family.Keep(classKey, key, limit))
        {
            kept.Remove(evicted);
        }

        return plan;
    }

    public void ForgetFamily(Guid familyId)
    {
        if (kept.TryGetValue(FamilyKey(familyId), out FamilyCache family))
        {
            family.Expiry.Cancel();
        }
    }

    private static string FamilyKey(Guid familyId) => $"content:{familyId:N}";

    private MemoryCacheEntryOptions EntryFor(FamilyCache family)
    {
        var entry = new MemoryCacheEntryOptions { SlidingExpiration = keptWhileUnused, Size = 1 };
        entry.AddExpirationToken(new CancellationChangeToken(family.Expiry.Token));

        return entry;
    }

    private FamilyCache FamilyOf(Guid familyId) =>
        kept.GetOrCreate(
            FamilyKey(familyId),
            entry =>
            {
                var family = new FamilyCache();
                entry.SlidingExpiration = keptWhileUnused;
                entry.Size = 0;
                entry.AddExpirationToken(new CancellationChangeToken(family.Expiry.Token));
                entry.RegisterPostEvictionCallback((_, _, _, _) => family.Expiry.Cancel());

                return family;
            }
        );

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

    private async Task<IReadOnlyList<ChapterPlan.PlanConcept>> ReadPlanAsync(string classKey, string chapterId, CancellationToken cancellationToken)
    {
        var plan =
            await ReadAsync<PlanDocument>(layout.PlanDocumentId(chapterId), classKey, cancellationToken) ?? throw new LanternException(LanternErrorCode.PlanNotFound);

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

    private static ChapterPlan.PlanConcept Join(
        PlanDocument.PlanConceptFile concept,
        int number,
        Dictionary<string, ChapterDocument.RefinedConceptFile> refined,
        Dictionary<string, ChapterDocument.QaFile> questions,
        string chapterId
    )
    {
        var source = refined.GetValueOrDefault(concept.ConceptId) ?? throw new InvalidOperationException($"The Plan of {chapterId} names a Concept its refined Chapter lacks.");

        return new ChapterPlan.PlanConcept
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

                    return new ChapterPlan.RecallQuestion(qa.Q, qa.A, qa.Try);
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
