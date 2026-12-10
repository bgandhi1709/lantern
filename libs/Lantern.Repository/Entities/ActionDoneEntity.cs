namespace Lantern.Repository.Entities;

internal sealed class ActionDoneEntity
{
    public string ActionType { get; set; }

    public string ActionId { get; set; }

    public string Subscriber { get; set; }
}
