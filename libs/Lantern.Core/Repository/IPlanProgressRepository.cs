using Lantern.Core.Models;

namespace Lantern.Core.Repository;

public interface IPlanProgressRepository : IProgressRepository
{
    Task<IReadOnlyList<AttemptProgress>> AttemptsAsync(
        Guid familyId,
        Guid childId,
        IReadOnlyCollection<string> chapterIds,
        CancellationToken cancellationToken
    );
}
