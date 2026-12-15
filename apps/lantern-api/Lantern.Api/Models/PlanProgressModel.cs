namespace Lantern.Api.Models;

public sealed class PlanProgressModel
{
    public bool Started { get; set; }

    public int? AttemptNumber { get; set; }

    public ChapterHeaderModel Chapter { get; set; }

    public IReadOnlyList<AttemptModel> Items { get; set; } = [];

    public string NextCursor { get; set; }
}
