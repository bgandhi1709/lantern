using Lantern.Core.Constants;
using Lantern.Core.Exceptions;
using Lantern.Core.Models;
using Lantern.Core.Repository;
using Lantern.Repository.Entities;
using Lantern.Repository.Filter;
using Lantern.Repository.UnitOfWork;
using Microsoft.EntityFrameworkCore;

namespace Lantern.Repository;

internal sealed class PlanProgressRepository(
    IUnitOfWork<ChildEntity> children,
    IUnitOfWork<PlanEntity> plans,
    IUnitOfWork<PlanProgressEntity> planProgress,
    IUnitOfWork<AttemptProgressEntity> attemptProgress,
    IUnitOfWork<ConceptProgressEntity> conceptProgress,
    IUnitOfWork<CheckAnswerEntity> checkAnswers,
    IChildDataFilter<PlanProgressEntity> planFilter,
    IChildDataFilter<AttemptProgressEntity> attemptFilter,
    IChildDataFilter<ConceptProgressEntity> conceptFilter,
    IChildDataFilter<CheckAnswerEntity> answerFilter,
    IBaseDataFilter<ChildEntity> childFilter,
    TimeProvider clock
) : IPlanProgressRepository
{
    private static readonly string Active = nameof(ChildStatus.Active);

    public async Task<IReadOnlyList<AttemptProgress>> AttemptsAsync(
        Guid familyId,
        Guid childId,
        IReadOnlyCollection<string> chapterIds,
        CancellationToken cancellationToken
    )
    {
        var answers = Answers(familyId);
        var query = AttemptRows(familyId, childId, chapterIds)
            .Select(row => new AttemptProgress
            {
                ChapterId = row.ChapterId,
                PlanId = row.Attempt.PlanId,
                AttemptNumber = row.Attempt.AttemptNumber,
                Open = row.Open,
                StartedAt = row.Attempt.StartedAt,
                CheckedAt = row.Attempt.CheckedAt,
                ConceptsChecked = answers
                    .Where(answer => answer.ChildId == row.Attempt.ChildId && answer.PlanId == row.Attempt.PlanId && answer.AttemptNumber == row.Attempt.AttemptNumber)
                    .Select(answer => answer.ConceptId)
                    .Distinct()
                    .Count(),
                Answers = answers
                    .Where(answer => answer.ChildId == row.Attempt.ChildId && answer.PlanId == row.Attempt.PlanId && answer.AttemptNumber == row.Attempt.AttemptNumber)
                    .OrderBy(answer => answer.ConceptId)
                    .ThenBy(answer => answer.QuestionNumber)
                    .Select(answer => new CheckAnswer { ConceptId = answer.ConceptId, QuestionNumber = answer.QuestionNumber, IsRight = answer.IsRight })
                    .ToList(),
            });

        return await query.ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AttemptProgress>> AttemptSummariesAsync(
        Guid familyId,
        Guid childId,
        IReadOnlyCollection<string> chapterIds,
        CancellationToken cancellationToken
    )
    {
        var answers = Answers(familyId);
        var query = AttemptRows(familyId, childId, chapterIds)
            .Select(row => new AttemptProgress
            {
                ChapterId = row.ChapterId,
                PlanId = row.Attempt.PlanId,
                AttemptNumber = row.Attempt.AttemptNumber,
                Open = row.Open,
                StartedAt = row.Attempt.StartedAt,
                CheckedAt = row.Attempt.CheckedAt,
                ConceptsChecked = answers
                    .Where(answer => answer.ChildId == row.Attempt.ChildId && answer.PlanId == row.Attempt.PlanId && answer.AttemptNumber == row.Attempt.AttemptNumber)
                    .Select(answer => answer.ConceptId)
                    .Distinct()
                    .Count(),
            });

        return await query.ToListAsync(cancellationToken);
    }

    private IQueryable<AttemptRow> AttemptRows(Guid familyId, Guid childId, IReadOnlyCollection<string> chapterIds) =>
        from attempt in Attempts(familyId)
        join progress in StartedPlans(familyId) on new { attempt.ChildId, attempt.PlanId } equals new { progress.ChildId, progress.PlanId }
        join plan in plans.EmptyQueryable on attempt.PlanId equals plan.PlanId
        where attempt.ChildId == childId && chapterIds.Contains(plan.ChapterId)
        orderby progress.StartedAt, attempt.PlanId, attempt.AttemptNumber
        select new AttemptRow
        {
            Attempt = attempt,
            ChapterId = plan.ChapterId,
            Open = progress.ClosedAt == null,
        };

    private IQueryable<CheckAnswerEntity> Answers(Guid familyId) => answerFilter.Implicit(checkAnswers.EmptyQueryable, children.EmptyQueryable, familyId);

    public async Task<PlanProgress> OpenAsync(Guid familyId, Guid childId, string targetId, CancellationToken cancellationToken)
    {
        var started = StartedPlans(familyId);
        var attempts = Attempts(familyId);

        var query =
            from progress in started
            join plan in plans.EmptyQueryable on progress.PlanId equals plan.PlanId
            where progress.ChildId == childId && progress.ClosedAt == null && plan.ChapterId == targetId
            select new PlanProgress
            {
                AttemptNumber = attempts
                    .Where(attempt => attempt.ChildId == progress.ChildId && attempt.PlanId == progress.PlanId)
                    .Max(attempt => (int?)attempt.AttemptNumber),
            };

        return await query.SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<PlanProgress> StartAsync(Guid familyId, Guid childId, string targetId, string contentId, CancellationToken cancellationToken)
    {
        PlanProgress open = null;

        await children.TransactionAsync(
            async () =>
            {
                await LockActiveChildAsync(familyId, childId, cancellationToken);
                open = await OpenAsync(familyId, childId, targetId, cancellationToken) ?? await AddPlanAsync(childId, targetId, contentId, cancellationToken);
            },
            cancellationToken
        );

        return open;
    }

    public async Task ConceptOpenedAsync(Guid familyId, ConceptKey concept, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        Task<int> ReopenAsync() => conceptProgress.UpdateAsync(ConceptRow(familyId, concept), set => set.SetProperty(entity => entity.LastOpenedAt, now), cancellationToken);

        if (await ReopenAsync() > 0)
        {
            return;
        }

        if (!await conceptProgress.TryAddAsync(NewConcept(concept, now), cancellationToken))
        {
            await ReopenAsync();
        }
    }

    private IQueryable<ConceptProgressEntity> ConceptRow(Guid familyId, ConceptKey concept) =>
        conceptFilter
            .Implicit(conceptProgress.EmptyQueryable, children.EmptyQueryable, familyId)
            .Where(entity =>
                entity.ChildId == concept.ChildId
                && entity.PlanId == concept.PlanId
                && entity.AttemptNumber == concept.AttemptNumber
                && entity.ConceptId == concept.ConceptId
            );

    private static ConceptProgressEntity NewConcept(ConceptKey concept, DateTimeOffset openedAt) =>
        new()
        {
            ChildId = concept.ChildId,
            PlanId = concept.PlanId,
            AttemptNumber = concept.AttemptNumber,
            ConceptId = concept.ConceptId,
            OpenedAt = openedAt,
            LastOpenedAt = openedAt,
        };

    private IQueryable<PlanProgressEntity> StartedPlans(Guid familyId) => planFilter.Implicit(planProgress.EmptyQueryable, children.EmptyQueryable, familyId);

    private IQueryable<AttemptProgressEntity> Attempts(Guid familyId) =>
        attemptFilter.Implicit(attemptProgress.EmptyQueryable, children.EmptyQueryable, familyId);

    private async Task LockActiveChildAsync(Guid familyId, Guid childId, CancellationToken cancellationToken)
    {
        var active = childFilter.Implicit(children.EmptyQueryable, familyId).Where(child => child.ChildId == childId && child.Status == Active);

        if (!await children.LockAsync(active, child => child.CreatedAt, cancellationToken))
        {
            throw new LanternException(LanternErrorCode.ChildNotFound);
        }
    }

    private async Task<PlanProgress> AddPlanAsync(Guid childId, string chapterId, string planId, CancellationToken cancellationToken)
    {
        const int firstAttempt = 1;
        var now = clock.GetUtcNow();

        if (!await plans.EmptyQueryable.AnyAsync(plan => plan.PlanId == planId, cancellationToken))
        {
            await plans.TryAddAsync(new PlanEntity { PlanId = planId, ChapterId = chapterId }, cancellationToken);
        }

        await planProgress.AddAsync(new PlanProgressEntity { ChildId = childId, PlanId = planId, StartedAt = now }, cancellationToken);
        await attemptProgress.AddAsync(new AttemptProgressEntity { ChildId = childId, PlanId = planId, AttemptNumber = firstAttempt, StartedAt = now }, cancellationToken);

        return new PlanProgress { AttemptNumber = firstAttempt };
    }

    private sealed class AttemptRow
    {
        public AttemptProgressEntity Attempt { get; init; }

        public string ChapterId { get; init; }

        public bool Open { get; init; }
    }
}
