namespace Lantern.Core.Models;

public sealed class PlanProgress : Progress
{
    public int? AttemptNumber { get; init; }

    public override bool Started => AttemptNumber is not null;
}
