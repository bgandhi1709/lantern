using Lantern.Core.Models;

namespace Lantern.Core.Repository;

public interface IProgressRepository
{
    Task<IReadOnlyList<AttemptProgress>> AttemptsAsync(
        Guid familyId,
        Guid childId,
        IReadOnlyCollection<string> chapterIds,
        CancellationToken cancellationToken
    );

    Task<PlanProgress> OpenPlanAsync(Guid familyId, Guid childId, string chapterId, CancellationToken cancellationToken);

    Task<PlanProgress> StartAsync(Guid familyId, Guid childId, string chapterId, string planId, CancellationToken cancellationToken);
}
