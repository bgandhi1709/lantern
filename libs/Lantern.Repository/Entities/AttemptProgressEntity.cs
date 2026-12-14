namespace Lantern.Repository.Entities;

internal sealed class AttemptProgressEntity : IChildEntity
{
    public Guid ChildId { get; set; }

    public string PlanId { get; set; }

    public int AttemptNumber { get; set; }

    public DateTimeOffset StartedAt { get; set; }

    public DateTimeOffset? CheckedAt { get; set; }
}
