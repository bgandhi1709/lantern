using Lantern.Core.Constants;
using Lantern.Core.Models;

namespace Lantern.Core.Repository;

public interface IContentRepository
{
    Task<ClassManifest> ClassAsync(Guid familyId, BoardType board, int classLevel, CancellationToken cancellationToken);

    Task<IReadOnlyList<PlanConcept>> PlanAsync(Guid familyId, BoardType board, int classLevel, string chapterId, CancellationToken cancellationToken);

    void ForgetFamily(Guid familyId);
}
