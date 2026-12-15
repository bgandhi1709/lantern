using Lantern.Core.Models;

namespace Lantern.Core.Repository;

public interface IProgressRepository
{
    Task<Progress> OpenAsync(Guid familyId, Guid childId, string targetId, CancellationToken cancellationToken);

    Task<Progress> StartAsync(Guid familyId, Guid childId, string targetId, string contentId, CancellationToken cancellationToken);
}
