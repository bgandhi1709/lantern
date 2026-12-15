namespace Lantern.Api.Models;

public sealed class ChapterPlanModel
{
    public string PlanId { get; set; }

    public string ChapterId { get; set; }

    public int Number { get; set; }

    public string Title { get; set; }

    public string Summary { get; set; }

    public string SubjectId { get; set; }

    public string SubjectName { get; set; }

    public int ClassLevel { get; set; }

    public IReadOnlyList<PlanConceptModel> Concepts { get; set; } = [];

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

    public sealed class RecallQuestionModel
    {
        public string Question { get; set; }

        public string Answer { get; set; }

        public string TryAtHome { get; set; }
    }
}
