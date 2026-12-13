namespace Lantern.Api.Models;

public sealed class ChapterPlanModel
{
    public string ChapterId { get; set; }

    public int Number { get; set; }

    public string Title { get; set; }

    public string Summary { get; set; }

    public string SubjectId { get; set; }

    public string SubjectName { get; set; }

    public int ClassLevel { get; set; }

    public IReadOnlyList<PlanConceptModel> Concepts { get; set; } = [];
}
