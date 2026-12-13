namespace Lantern.Repository.Entities;

internal sealed class ActionEntity
{
    public string ActionType { get; set; }

    public string ActionId { get; set; }

    public string Payload { get; set; }

    public string TraceParent { get; set; }

    public DateTimeOffset RecordedAt { get; set; }

    public DateTimeOffset LastSentAt { get; set; }

    public DateTimeOffset? ConfirmedAt { get; set; }
}
