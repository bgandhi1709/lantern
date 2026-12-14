namespace Lantern.Repository.Entities;

internal sealed class PlanProgressEntity : IChildEntity
{
    public Guid ChildId { get; set; }

    public string PlanId { get; set; }

    public DateTimeOffset StartedAt { get; set; }

    public DateTimeOffset? ClosedAt { get; set; }

    public string ClosedAs { get; set; }
}
