using Lantern.Core.Constants;
using Lantern.Core.Exceptions;
using Lantern.Core.Models;
using Lantern.Core.Repository;
using Lantern.Core.Service;

namespace Lantern.Base.Services;

internal sealed class PlanProgressService(ISubjectService subjects, IPlanProgressRepository progress, IPageCalculator pages) : IPlanProgressService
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

        var familyId = childPlan.Child.FamilyId;
        await progress.StartAsync(familyId, childId, plan.ChapterId, plan.PlanId, cancellationToken);
        var attempts = await progress.AttemptsAsync(familyId, childId, [plan.ChapterId], cancellationToken);
        if (OpenAttempt(attempts) is { } open && plan.Concepts.Count > 0)
        {
            await progress.ConceptOpenedAsync(familyId, new ConceptKey(childId, open.PlanId, open.AttemptNumber, plan.Concepts[0].ConceptId), cancellationToken);
        }

        return ProgressOf(plan, attempts, null, null);
    }

    public async Task<PlanProgress> ConceptOpenedAsync(Guid childId, string targetId, string conceptId, CancellationToken cancellationToken)
    {
        var childPlan = await subjects.ChildPlanAsync(childId, targetId, cancellationToken);
        var (child, plan) = (childPlan.Child, childPlan.Plan);
        if (plan.Concepts.All(concept => concept.ConceptId != conceptId))
        {
            throw new LanternException(LanternErrorCode.ConceptNotFound);
        }

        var attempts = await progress.AttemptsAsync(child.FamilyId, child.ChildId, [plan.ChapterId], cancellationToken);
        if (OpenAttempt(attempts) is { } open)
        {
            await progress.ConceptOpenedAsync(child.FamilyId, new ConceptKey(childId, open.PlanId, open.AttemptNumber, conceptId), cancellationToken);
        }

        return ProgressOf(plan, attempts, null, null);
    }

    private async Task<PlanProgress> ProgressOfAsync(ChildPlan childPlan, int? limit, string cursor, CancellationToken cancellationToken)
    {
        var (child, plan) = (childPlan.Child, childPlan.Plan);
        var attempts = await progress.AttemptsAsync(child.FamilyId, child.ChildId, [plan.ChapterId], cancellationToken);

        return ProgressOf(plan, attempts, limit, cursor);
    }

    private PlanProgress ProgressOf(ChapterPlan plan, IReadOnlyList<AttemptProgress> attempts, int? limit, string cursor)
    {
        var page = pages.Slice(History(attempts, plan.Concepts), limit, cursor);
        var open = OpenAttempt(attempts);
        var stages = ConceptStage.InBookOrder(plan.Concepts, open);

        return new PlanProgress
        {
            AttemptNumber = open?.AttemptNumber,
            CurrentConceptId = stages.FirstOrDefault(stage => !stage.Checked)?.ConceptId,
            Concepts = stages,
            Chapter = new ChapterHeader(plan.Place, new ChapterProgress(attempts, plan.Concepts.Count)),
            Items = page.Items,
            NextCursor = page.NextCursor,
        };
    }

    private static AttemptProgress OpenAttempt(IReadOnlyList<AttemptProgress> attempts) => attempts.LastOrDefault(attempt => attempt.Open);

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
                    ConceptsChecked = attempt.ConceptsChecked,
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
