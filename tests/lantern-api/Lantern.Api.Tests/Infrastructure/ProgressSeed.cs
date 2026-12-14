using Lantern.Repository;
using Lantern.Repository.Entities;
using Microsoft.EntityFrameworkCore;

namespace Lantern.Api.Tests.Infrastructure;

internal sealed class ProgressSeed(SqlProbe sql)
{
    public async Task StartAsync(Guid childId, string chapterId, DateTimeOffset at, string planId = null)
    {
        planId ??= $"plan:{chapterId}";
        await using var context = sql.Context();
        if (await context.Set<PlanEntity>().FindAsync(planId) is null)
        {
            context.Add(new PlanEntity { PlanId = planId, ChapterId = chapterId });
        }

        if (await context.Set<PlanProgressEntity>().FindAsync(childId, planId) is null)
        {
            context.Add(new PlanProgressEntity { ChildId = childId, PlanId = planId, StartedAt = at });
        }

        await context.SaveChangesAsync();
        var attempts = await context.Set<AttemptProgressEntity>().CountAsync(row => row.ChildId == childId && row.PlanId == planId);
        context.Add(new AttemptProgressEntity { ChildId = childId, PlanId = planId, AttemptNumber = attempts + 1, StartedAt = at });
        await context.SaveChangesAsync();
    }

    public async Task TaughtAsync(Guid childId, string chapterId, DateTimeOffset at, params string[] conceptIds)
    {
        await using var context = sql.Context();
        var attempt = await LatestAsync(context, childId, chapterId);
        context.AddRange(conceptIds.Select(id => Concept(attempt, id, at, at)));
        await context.SaveChangesAsync();
    }

    public async Task CheckAsync(Guid childId, string chapterId, DateTimeOffset at, params (string ConceptId, bool Right)[] marks)
    {
        await using var context = sql.Context();
        var attempt = await LatestAsync(context, childId, chapterId);
        attempt.CheckedAt = at;
        foreach (var concept in marks.GroupBy(mark => mark.ConceptId))
        {
            if (await context.Set<ConceptProgressEntity>().FindAsync(childId, attempt.PlanId, attempt.AttemptNumber, concept.Key) is null)
            {
                context.Add(Concept(attempt, concept.Key, at, null));
                await context.SaveChangesAsync();
            }

            context.AddRange(
                concept.Select((mark, index) => new CheckAnswerEntity
                {
                    ChildId = childId,
                    PlanId = attempt.PlanId,
                    AttemptNumber = attempt.AttemptNumber,
                    ConceptId = concept.Key,
                    QuestionNumber = index + 1,
                    IsRight = mark.Right,
                })
            );
        }

        await context.SaveChangesAsync();
    }

    private static ConceptProgressEntity Concept(AttemptProgressEntity attempt, string conceptId, DateTimeOffset at, DateTimeOffset? taughtAt) =>
        new()
        {
            ChildId = attempt.ChildId,
            PlanId = attempt.PlanId,
            AttemptNumber = attempt.AttemptNumber,
            ConceptId = conceptId,
            OpenedAt = at,
            LastOpenedAt = at,
            TaughtAt = taughtAt,
        };

    private static async Task<AttemptProgressEntity> LatestAsync(LanternContext context, Guid childId, string chapterId)
    {
        var plans = context.Set<PlanEntity>().Where(plan => plan.ChapterId == chapterId).Select(plan => plan.PlanId);

        return await context.Set<AttemptProgressEntity>()
            .Where(row => row.ChildId == childId && plans.Contains(row.PlanId))
            .OrderByDescending(row => row.StartedAt)
            .ThenByDescending(row => row.AttemptNumber)
            .FirstAsync();
    }
}
