using Lantern.Core.Models;

namespace Lantern.Base.Services;

public interface IProgressService
{
    Task<PlanProgress> OfAsync(string kind, Guid childId, string chapterId, CancellationToken cancellationToken);

    Task<PlanProgress> StartAsync(string kind, Guid childId, string chapterId, string id, CancellationToken cancellationToken);
}
