namespace Lantern.Api.Models;

public sealed class PlanConceptModel
{
    public string ConceptId { get; set; }

    public int Number { get; set; }

    public string Name { get; set; }

    public string Summary { get; set; }

    public string Explain { get; set; }

    public string HowTheBookShowsIt { get; set; }

    public string DoItTogether { get; set; }

    public string WatchOut { get; set; }

    public string ParentNote { get; set; }

    public string QuickCheck { get; set; }

    public IReadOnlyList<RecallQuestionModel> Recall { get; set; } = [];

    public bool HasVideo { get; set; }
}
