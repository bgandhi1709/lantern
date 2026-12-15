namespace Lantern.Core.Models;

public sealed class ChildPlan(Child child, ChapterPlan plan)
{
    public Child Child { get; } = child;

    public ChapterPlan Plan { get; } = plan;
}
