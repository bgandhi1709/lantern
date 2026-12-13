namespace Lantern.Core.Models;

public sealed class PlanConcept
{
    public string ConceptId { get; init; }

    public int Number { get; init; }

    public string Name { get; init; }

    public string Summary { get; init; }

    public string Explain { get; init; }

    public string HowTheBookShowsIt { get; init; }

    public string DoItTogether { get; init; }

    public string WatchOut { get; init; }

    public string ParentNote { get; init; }

    public string QuickCheck { get; init; }

    public IReadOnlyList<RecallQuestion> Recall { get; init; } = [];

    public bool HasVideo { get; init; }
}
