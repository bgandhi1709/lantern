using Lantern.Core.Constants;
using Lantern.Core.Exceptions;
using Lantern.Core.Models;
using Lantern.Core.Repository;
using Lantern.Core.Service;

namespace Lantern.Base.Services;

internal sealed class PlanProgressService(ISubjectService subjects, IServiceBase<Child> children, IProgressRepository progress) : IPlanProgressService
{
    public async Task<PlanProgress> OfAsync(Guid childId, string chapterId, CancellationToken cancellationToken)
    {
        await subjects.PlanAsync(childId, chapterId, cancellationToken);
        var child = await children.SingleAsync(childId, cancellationToken);

        return await progress.OpenPlanAsync(child.FamilyId, childId, chapterId, cancellationToken) ?? new PlanProgress();
    }

    public async Task<PlanProgress> StartAsync(Guid childId, string chapterId, string planId, CancellationToken cancellationToken)
    {
        var plan = await subjects.PlanAsync(childId, chapterId, cancellationToken);
        if (plan.PlanId != planId)
        {
            throw new LanternException(LanternErrorCode.PlanNotFound);
        }

        var child = await children.SingleAsync(childId, cancellationToken);

        return await progress.StartAsync(child.FamilyId, childId, plan.ChapterId, plan.PlanId, cancellationToken);
    }
}
