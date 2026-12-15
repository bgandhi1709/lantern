using Lantern.Core.Models;

namespace Lantern.Base.Services;

public interface IProgressService
{
    Task<PlanProgress> OfPlanAsync(Guid childId, string chapterId, CancellationToken cancellationToken);

    Task<PlanProgress> StartAsync(Guid childId, string chapterId, string planId, CancellationToken cancellationToken);
}
