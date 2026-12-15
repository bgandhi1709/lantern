using Lantern.Core.Models;

namespace Lantern.Base.Services;

public interface IProgressService
{
    Task<Progress> OfAsync(Guid childId, string targetId, CancellationToken cancellationToken);

    Task<ProgressHistory> HistoryAsync(Guid childId, string targetId, int? limit, string cursor, CancellationToken cancellationToken);

    Task<Progress> StartAsync(Guid childId, string targetId, string contentId, CancellationToken cancellationToken);
}
