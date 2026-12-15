using Lantern.Core.Constants;
using Lantern.Core.Exceptions;
using Lantern.Core.Models;
using Lantern.Core.Repository;
using Lantern.Core.Service;

namespace Lantern.Base.Services;

internal sealed class PlanProgressService(ISubjectService subjects, IServiceBase<Child> children, IPlanProgressRepository progress, IPageCalculator pages)
    : IProgressService
{
    public async Task<Progress> OfAsync(Guid childId, string chapterId, int? limit, string cursor, CancellationToken cancellationToken)
    {
        var plan = await subjects.PlanAsync(childId, chapterId, cancellationToken);
        var child = await children.SingleAsync(childId, cancellationToken);
        var attempts = await progress.AttemptsAsync(child.FamilyId, childId, [plan.ChapterId], cancellationToken);
        var open = await progress.OpenAsync(child.FamilyId, childId, plan.ChapterId, cancellationToken) as PlanProgress;
        var page = pages.Slice(History(attempts, plan.Concepts), limit, cursor);

        return new PlanProgress
        {
            AttemptNumber = open?.AttemptNumber,
            Chapter = new ChapterHeader(plan.Place, attempts.Count == 0 ? null : new ChapterProgress(attempts, plan.Concepts.Count)),
            Items = page.Items,
            NextCursor = page.NextCursor,
        };
    }

    public async Task<Progress> StartAsync(Guid childId, string chapterId, string planId, CancellationToken cancellationToken)
    {
        var plan = await subjects.PlanAsync(childId, chapterId, cancellationToken);
        if (plan.PlanId != planId)
        {
            throw new LanternException(LanternErrorCode.PlanNotFound);
        }

        var child = await children.SingleAsync(childId, cancellationToken);

        await progress.StartAsync(child.FamilyId, childId, plan.ChapterId, plan.PlanId, cancellationToken);

        return await OfAsync(childId, chapterId, null, null, cancellationToken);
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
