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
        var started = StartedPlans(familyId);
        var attempts = Attempts(familyId);
        var concepts = conceptFilter.Implicit(conceptProgress.EmptyQueryable, children.EmptyQueryable, familyId);
        var answers = answerFilter.Implicit(checkAnswers.EmptyQueryable, children.EmptyQueryable, familyId);

        var query =
            from attempt in attempts
            join progress in started on new { attempt.ChildId, attempt.PlanId } equals new { progress.ChildId, progress.PlanId }
            join plan in plans.EmptyQueryable on attempt.PlanId equals plan.PlanId
            where attempt.ChildId == childId && chapterIds.Contains(plan.ChapterId)
            orderby progress.StartedAt, attempt.PlanId, attempt.AttemptNumber
            select new AttemptProgress
            {
                ChapterId = plan.ChapterId,
                PlanId = attempt.PlanId,
                AttemptNumber = attempt.AttemptNumber,
                Open = progress.ClosedAt == null,
                StartedAt = attempt.StartedAt,
                CheckedAt = attempt.CheckedAt,
                ConceptsTaught = concepts.Count(concept =>
                    concept.ChildId == attempt.ChildId
                    && concept.PlanId == attempt.PlanId
                    && concept.AttemptNumber == attempt.AttemptNumber
                    && concept.TaughtAt != null
                ),
                Answers = answers
                    .Where(answer => answer.ChildId == attempt.ChildId && answer.PlanId == attempt.PlanId && answer.AttemptNumber == attempt.AttemptNumber)
                    .OrderBy(answer => answer.ConceptId)
                    .ThenBy(answer => answer.QuestionNumber)
                    .Select(answer => new CheckAnswer { ConceptId = answer.ConceptId, QuestionNumber = answer.QuestionNumber, IsRight = answer.IsRight })
                    .ToList(),
            };

        return await query.ToListAsync(cancellationToken);
    }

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
}
