using Lantern.Core.Models;

namespace Lantern.Base.Services;

public interface IPlanProgressService
{
    Task<PlanProgress> OfAsync(Guid childId, string chapterId, CancellationToken cancellationToken);

    Task<PlanProgress> StartAsync(Guid childId, string chapterId, string planId, CancellationToken cancellationToken);
}
