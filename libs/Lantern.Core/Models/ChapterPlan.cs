using Lantern.Core.Constants;

namespace Lantern.Core.Models;

public sealed class ChapterPlan(BoardType board, ChapterPlace place, int classLevel, IReadOnlyList<PlanConcept> concepts)
{
    public BoardType Board { get; } = board;

    public string BookId { get; } = place.Chapter.BookId;

    public string ChapterId { get; } = place.Chapter.ChapterId;

    public int Number { get; } = place.Number;

    public string Title { get; } = place.Chapter.Title;

    public string Summary { get; } = place.Chapter.Summary;

    public string SubjectId { get; } = place.SubjectId;

    public string SubjectName { get; } = place.SubjectName;

    public int ClassLevel { get; } = classLevel;

    public IReadOnlyList<PlanConcept> Concepts { get; } = concepts;
}
