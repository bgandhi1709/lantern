namespace Lantern.Core.Models;

public sealed class PlanProgress : Progress
{
    public int? AttemptNumber { get; init; }

    public string CurrentConceptId { get; init; }

    public IReadOnlyList<ConceptStage> Concepts { get; init; } = [];

    public ChapterHeader Chapter { get; init; }

    public IReadOnlyList<Attempt> Items { get; init; } = [];

    public string NextCursor { get; init; }

    public override bool Started => AttemptNumber is not null;
}
