using Lantern.Core.Constants;
using Lantern.Core.Exceptions;
using Lantern.Core.Models;
using Lantern.Core.Repository;
using Lantern.Core.Service;

namespace Lantern.Base.Services;

internal sealed class PlanProgressService(ISubjectService subjects, IPlanProgressRepository progress, IPageCalculator pages) : IProgressService<PlanProgress>
{
    public async Task<PlanProgress> OfAsync(Guid childId, string targetId, int? limit, string cursor, CancellationToken cancellationToken)
    {
        var childPlan = await subjects.ChildPlanAsync(childId, targetId, cancellationToken);

        return await ProgressOfAsync(childPlan, limit, cursor, cancellationToken);
    }

    public async Task<PlanProgress> StartAsync(Guid childId, string targetId, string contentId, CancellationToken cancellationToken)
    {
        var childPlan = await subjects.ChildPlanAsync(childId, targetId, cancellationToken);
        var plan = childPlan.Plan;
        if (plan.PlanId != contentId)
        {
            throw new LanternException(LanternErrorCode.PlanNotFound);
        }

        await progress.StartAsync(childPlan.Child.FamilyId, childId, plan.ChapterId, plan.PlanId, cancellationToken);

        return await ProgressOfAsync(childPlan, null, null, cancellationToken);
    }

    private async Task<PlanProgress> ProgressOfAsync(ChildPlan childPlan, int? limit, string cursor, CancellationToken cancellationToken)
    {
        var (child, plan) = (childPlan.Child, childPlan.Plan);
        var attempts = await progress.AttemptsAsync(child.FamilyId, child.ChildId, [plan.ChapterId], cancellationToken);
        var page = pages.Slice(History(attempts, plan.Concepts), limit, cursor);

        return new PlanProgress
        {
            AttemptNumber = attempts.LastOrDefault(attempt => attempt.Open)?.AttemptNumber,
            Chapter = new ChapterHeader(plan.Place, attempts.Count == 0 ? null : new ChapterProgress(attempts, plan.Concepts.Count)),
            Items = page.Items,
            NextCursor = page.NextCursor,
        };
    }

    private static IReadOnlyList<Attempt> History(IReadOnlyList<AttemptProgress> attempts, IReadOnlyList<ChapterPlan.PlanConcept> concepts)
    {
        var names = concepts.ToDictionary(concept => concept.ConceptId, concept => concept.Name);

        return
        [
            .. attempts
                .Select((attempt, index) => new Attempt
                {
                    AttemptNumber = index + 1,
                    PlannedAt = attempt.StartedAt,
                    ConceptCount = concepts.Count,
                    ConceptsDone = attempt.ConceptsTaught,
                    Checks = ChecksOf(attempt, names),
                })
                .Reverse(),
        ];
    }

    private static IReadOnlyList<Check> ChecksOf(AttemptProgress attempt, Dictionary<string, string> names) =>
        attempt.CheckedAt is { } takenAt
            ?
            [
                new Check
                {
                    CheckId = $"{attempt.PlanId}:{attempt.AttemptNumber}",
                    CheckNumber = 1,
                    TakenAt = takenAt,
                    Right = attempt.Answers.Count(answer => answer.IsRight),
                    Of = attempt.Answers.Count,
                    Results =
                    [
                        .. attempt.Answers.Select(answer => new CheckedConcept
                        {
                            ConceptId = answer.ConceptId,
                            Title = names[answer.ConceptId],
                            Right = answer.IsRight,
                        }),
                    ],
                },
            ]
            : [];
}
