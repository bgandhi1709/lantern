using Lantern.Core.Models;
using Lantern.Core.Repository;
using Lantern.Repository.Entities;
using Lantern.Repository.Filter;
using Lantern.Repository.UnitOfWork;
using Microsoft.EntityFrameworkCore;

namespace Lantern.Repository;

internal sealed class ProgressRepository(
    IUnitOfWork<ChildEntity> children,
    IUnitOfWork<PlanEntity> plans,
    IUnitOfWork<PlanProgressEntity> planProgress,
    IUnitOfWork<AttemptProgressEntity> attemptProgress,
    IUnitOfWork<ConceptProgressEntity> conceptProgress,
    IUnitOfWork<CheckAnswerEntity> checkAnswers,
    IChildDataFilter<PlanProgressEntity> planFilter,
    IChildDataFilter<AttemptProgressEntity> attemptFilter,
    IChildDataFilter<ConceptProgressEntity> conceptFilter,
    IChildDataFilter<CheckAnswerEntity> answerFilter
) : IProgressRepository
{
    public async Task<IReadOnlyList<AttemptProgress>> AttemptsAsync(
        Guid familyId,
        Guid childId,
        IReadOnlyCollection<string> chapterIds,
        CancellationToken cancellationToken
    )
    {
        var started = planFilter.Implicit(planProgress.EmptyQueryable, children.EmptyQueryable, familyId);
        var attempts = attemptFilter.Implicit(attemptProgress.EmptyQueryable, children.EmptyQueryable, familyId);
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
}
