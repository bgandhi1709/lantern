using Lantern.Core.Models;

namespace Lantern.Base.Services;

public interface IProgressService<TProgress>
    where TProgress : Progress
{
    Task<TProgress> OfAsync(Guid childId, string targetId, int? limit, string cursor, CancellationToken cancellationToken);

    Task<TProgress> StartAsync(Guid childId, string targetId, string contentId, CancellationToken cancellationToken);
}
