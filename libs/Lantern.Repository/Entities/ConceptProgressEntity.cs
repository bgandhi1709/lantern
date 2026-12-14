namespace Lantern.Repository.Entities;

internal sealed class ConceptProgressEntity : IChildEntity
{
    public Guid ChildId { get; set; }

    public string PlanId { get; set; }

    public int AttemptNumber { get; set; }

    public string ConceptId { get; set; }

    public DateTimeOffset OpenedAt { get; set; }

    public DateTimeOffset LastOpenedAt { get; set; }

    public DateTimeOffset? TaughtAt { get; set; }
}
