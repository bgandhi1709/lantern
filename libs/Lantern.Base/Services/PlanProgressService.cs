using Lantern.Core.Constants;
using Lantern.Core.Exceptions;
using Lantern.Core.Models;
using Lantern.Core.Repository;
using Lantern.Core.Service;

namespace Lantern.Base.Services;

internal sealed class PlanProgressService(ISubjectService subjects, IServiceBase<Child> children, IPlanProgressRepository progress) : IProgressService
{
    public async Task<Progress> OfAsync(Guid childId, string chapterId, int? limit, string cursor, CancellationToken cancellationToken)
    {
        var history = await subjects.AttemptsAsync(childId, chapterId, limit, cursor, cancellationToken);
        var child = await children.SingleAsync(childId, cancellationToken);
        var open = await progress.OpenAsync(child.FamilyId, childId, chapterId, cancellationToken) as PlanProgress;

        return new PlanProgress
        {
            AttemptNumber = open?.AttemptNumber,
            Chapter = history.Chapter,
            Items = history.Items,
            NextCursor = history.NextCursor,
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
}
