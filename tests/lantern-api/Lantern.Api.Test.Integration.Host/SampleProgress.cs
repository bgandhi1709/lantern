using Lantern.Core.Constants;
using Lantern.Core.Exceptions;
using Lantern.Core.Models;
using Lantern.Core.Repository;
using Lantern.Core.Storage;
using Lantern.Repository.Entities;
using Lantern.Repository.UnitOfWork;
using Microsoft.EntityFrameworkCore;

namespace Lantern.Api.Test.Integration.Host;

internal sealed class SampleProgress(
    IUnitOfWork<ChildEntity> children,
    IUnitOfWork<PlanEntity> plans,
    IUnitOfWork<PlanProgressEntity> planProgress,
    IUnitOfWork<AttemptProgressEntity> attemptProgress,
    IUnitOfWork<ConceptProgressEntity> conceptProgress,
    IUnitOfWork<CheckAnswerEntity> checkAnswers,
    IRepositoryBase<Family> families,
    IContentRepository content,
    ContentLayout layout,
    TimeProvider clock
)
{
    private const string ActiveStatus = "Active";

    private static readonly Sample[] Samples =
    [
        new(DaysAgo: 18, Taught: int.MaxValue, Wrong: 2, AgainDaysAgo: 3, AgainTaught: 1),
        new(DaysAgo: 12, Taught: int.MaxValue, Wrong: 2),
        new(DaysAgo: 5, Taught: int.MaxValue),
        new(DaysAgo: 1, Taught: 1),
    ];

    public async Task<int> SeedAsync(Guid? onlyChild, bool reset, CancellationToken cancellationToken)
    {
        var seeded = 0;
        foreach (var child in await children.EmptyQueryable.Where(row => row.Status == ActiveStatus).ToListAsync(cancellationToken))
        {
            if ((onlyChild is null || onlyChild == child.ChildId) && await SeedChildAsync(child, reset, cancellationToken))
            {
                seeded++;
            }
        }

        return seeded;
    }

    private async Task<bool> SeedChildAsync(ChildEntity child, bool reset, CancellationToken cancellationToken)
    {
        var started = planProgress.EmptyQueryable.Where(row => row.ChildId == child.ChildId);
        if (reset)
        {
            await planProgress.RemoveAsync(started, cancellationToken);
        }

        if (await started.AnyAsync(cancellationToken))
        {
            return false;
        }

        var family = await families.SingleAsync(child.FamilyId, child.FamilyId, cancellationToken);
        try
        {
            var manifest = await content.ClassAsync(child.FamilyId, family.Board, child.ClassLevel, cancellationToken);
            var chapters = manifest.Subjects.Find(candidate => candidate.Chapters.Count > 0)?.Chapters ?? [];
            foreach (var (chapter, sample) in chapters.Zip(Samples))
            {
                var concepts = await content.PlanAsync(child.FamilyId, family.Board, child.ClassLevel, chapter.ChapterId, cancellationToken);
                await StartAsync(child.ChildId, chapter.ChapterId, [.. concepts.Select(concept => concept.ConceptId)], sample, cancellationToken);
            }

            return chapters.Count > 0;
        }
        catch (LanternException ex) when (ex.Code is LanternErrorCode.ContentNotReady or LanternErrorCode.PlanNotFound)
        {
            return false;
        }
    }

    private async Task StartAsync(Guid childId, string chapterId, IReadOnlyList<string> conceptIds, Sample sample, CancellationToken cancellationToken)
    {
        var planId = layout.PlanDocumentId(chapterId);
        var at = clock.GetUtcNow().AddDays(-sample.DaysAgo);
        await plans.TryAddAsync(new PlanEntity { PlanId = planId, ChapterId = chapterId }, cancellationToken);
        await planProgress.AddAsync(new PlanProgressEntity { ChildId = childId, PlanId = planId, StartedAt = at }, cancellationToken);
        await AttemptAsync(childId, planId, 1, conceptIds.Take(sample.Taught), at, sample.Wrong, cancellationToken);
        if (sample.AgainDaysAgo is { } again)
        {
            await AttemptAsync(childId, planId, 2, conceptIds.Take(sample.AgainTaught), clock.GetUtcNow().AddDays(-again), null, cancellationToken);
        }
    }

    private async Task AttemptAsync(
        Guid childId,
        string planId,
        int number,
        IEnumerable<string> taught,
        DateTimeOffset at,
        int? wrong,
        CancellationToken cancellationToken
    )
    {
        var concepts = taught.ToList();
        await attemptProgress.AddAsync(
            new AttemptProgressEntity { ChildId = childId, PlanId = planId, AttemptNumber = number, StartedAt = at, CheckedAt = wrong is null ? null : at },
            cancellationToken
        );
        await conceptProgress.AddAsync(
            [.. concepts.Select(id => new ConceptProgressEntity { ChildId = childId, PlanId = planId, AttemptNumber = number, ConceptId = id, OpenedAt = at, LastOpenedAt = at, TaughtAt = at })],
            cancellationToken
        );
        if (wrong is { } missed)
        {
            await checkAnswers.AddAsync(
                [.. concepts.Select((id, index) => new CheckAnswerEntity { ChildId = childId, PlanId = planId, AttemptNumber = number, ConceptId = id, QuestionNumber = 1, IsRight = index < concepts.Count - missed })],
                cancellationToken
            );
        }
    }

    private sealed record Sample(int DaysAgo, int Taught, int? Wrong = null, int? AgainDaysAgo = null, int AgainTaught = 0);
}
