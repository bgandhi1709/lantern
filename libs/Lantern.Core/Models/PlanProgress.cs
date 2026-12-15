namespace Lantern.Core.Models;

public sealed class PlanProgress
{
    public int? AttemptNumber { get; init; }

    public bool Started => AttemptNumber is not null;
}
