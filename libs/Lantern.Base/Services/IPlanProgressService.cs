using Lantern.Core.Models;

namespace Lantern.Base.Services;

public interface IPlanProgressService : IProgressService<PlanProgress>
{
    Task<PlanProgress> ConceptOpenedAsync(Guid childId, string targetId, string conceptId, CancellationToken cancellationToken);
}
