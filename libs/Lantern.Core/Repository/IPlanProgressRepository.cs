using Lantern.Core.Models;

namespace Lantern.Core.Repository;

public interface IPlanProgressRepository : IProgressRepository<PlanProgress>
{
    Task<IReadOnlyList<AttemptProgress>> AttemptsAsync(
        Guid familyId,
        Guid childId,
        IReadOnlyCollection<string> chapterIds,
        CancellationToken cancellationToken
    );

    Task<IReadOnlyList<AttemptProgress>> AttemptSummariesAsync(
        Guid familyId,
        Guid childId,
        IReadOnlyCollection<string> chapterIds,
        CancellationToken cancellationToken
    );

    Task ConceptOpenedAsync(Guid familyId, ConceptKey concept, CancellationToken cancellationToken);
}
