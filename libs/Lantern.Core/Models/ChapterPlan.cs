using Lantern.Core.Constants;

namespace Lantern.Core.Models;

public sealed class ChapterPlan(BoardType board, ChapterPlace place, string planId, int classLevel, IReadOnlyList<ChapterPlan.PlanConcept> concepts)
{
    public BoardType Board { get; } = board;

    public ChapterPlace Place { get; } = place;

    public string BookId { get; } = place.Chapter.BookId;

    public string ChapterId { get; } = place.Chapter.ChapterId;

    public string PlanId { get; } = planId;

    public int Number { get; } = place.Number;

    public string Title { get; } = place.Chapter.Title;

    public string Summary { get; } = place.Chapter.Summary;

    public string SubjectId { get; } = place.SubjectId;

    public string SubjectName { get; } = place.SubjectName;

    public int ClassLevel { get; } = classLevel;

    public IReadOnlyList<PlanConcept> Concepts { get; } = concepts;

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

    public sealed class RecallQuestion(string question, string answer, string tryAtHome)
    {
        public string Question { get; } = question;

        public string Answer { get; } = answer;

        public string TryAtHome { get; } = tryAtHome;
    }
}
