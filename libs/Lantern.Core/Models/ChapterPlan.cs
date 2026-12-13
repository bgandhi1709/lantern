namespace Lantern.Core.Models;

public sealed class ChapterPlan(ChapterPlace place, int classLevel, IReadOnlyList<PlanConcept> concepts)
{
    public string ChapterId { get; } = place.Chapter.ChapterId;

    public int Number { get; } = place.Number;

    public string Title { get; } = place.Chapter.Title;

    public string Summary { get; } = place.Chapter.Summary;

    public string SubjectId { get; } = place.SubjectId;

    public string SubjectName { get; } = place.SubjectName;

    public int ClassLevel { get; } = classLevel;

    public IReadOnlyList<PlanConcept> Concepts { get; } = concepts;
}
