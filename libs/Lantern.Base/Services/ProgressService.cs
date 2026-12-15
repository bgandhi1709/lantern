using Lantern.Core.Constants;
using Lantern.Core.Exceptions;
using Lantern.Core.Models;
using Lantern.Core.Repository;
using Lantern.Core.Service;

namespace Lantern.Base.Services;

internal sealed class ProgressService(ISubjectService subjects, IServiceBase<Child> children, IProgressRepository progress) : IProgressService
{
    public Task<PlanProgress> OfAsync(string kind, Guid childId, string chapterId, CancellationToken cancellationToken) =>
        kind == ProgressKind.Plan ? OfPlanAsync(childId, chapterId, cancellationToken) : throw Unknown();

    public Task<PlanProgress> StartAsync(string kind, Guid childId, string chapterId, string id, CancellationToken cancellationToken) =>
        kind == ProgressKind.Plan ? StartPlanAsync(childId, chapterId, id, cancellationToken) : throw Unknown();

    private static LanternException Unknown() => new(LanternErrorCode.ProgressKindUnknown);

    private async Task<PlanProgress> OfPlanAsync(Guid childId, string chapterId, CancellationToken cancellationToken)
    {
        await subjects.PlanAsync(childId, chapterId, cancellationToken);
        var child = await children.SingleAsync(childId, cancellationToken);

        return await progress.OpenPlanAsync(child.FamilyId, childId, chapterId, cancellationToken) ?? new PlanProgress();
    }

    private async Task<PlanProgress> StartPlanAsync(Guid childId, string chapterId, string planId, CancellationToken cancellationToken)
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
