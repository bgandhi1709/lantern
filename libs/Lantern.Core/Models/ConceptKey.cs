namespace Lantern.Core.Models;

public sealed class ConceptKey(Guid childId, string planId, int attemptNumber, string conceptId)
{
    public Guid ChildId { get; } = childId;

    public string PlanId { get; } = planId;

    public int AttemptNumber { get; } = attemptNumber;

    public string ConceptId { get; } = conceptId;
}
