using Lantern.Core.Models;

namespace Lantern.Core.Repository;

public interface IProgressRepository<TProgress>
    where TProgress : Progress
{
    Task<TProgress> OpenAsync(Guid familyId, Guid childId, string targetId, CancellationToken cancellationToken);

    Task<TProgress> StartAsync(Guid familyId, Guid childId, string targetId, string contentId, CancellationToken cancellationToken);
}
