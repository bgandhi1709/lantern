namespace Lantern.Api.Models;

public sealed class ProgressModel
{
    public bool Started { get; set; }

    public int? AttemptNumber { get; set; }
}
