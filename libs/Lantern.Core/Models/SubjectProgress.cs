using Lantern.Core.Constants;

namespace Lantern.Core.Models;

public sealed class SubjectProgress(IReadOnlyList<ChapterEntry> chapters)
{
    public int ConceptsChecked { get; } = chapters.Where(chapter => chapter.ConceptCount is not null).Sum(chapter => chapter.ConceptsChecked);

    public int ConceptCount { get; } = chapters.Sum(chapter => chapter.ConceptCount ?? 0);

    public int ChaptersComplete { get; } = chapters.Count(chapter => chapter.Action == ChapterAction.OpenPlan);

    public int ChapterCount { get; } = chapters.Count;
}
