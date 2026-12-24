using Lantern.Core.Constants;

namespace Lantern.Core.Models;

public sealed class ChapterEntry
{
    public ChapterEntry(Chapter chapter, ChapterProgress progress)
    {
        ArgumentNullException.ThrowIfNull(chapter);
        ArgumentNullException.ThrowIfNull(progress);

        ChapterId = chapter.ChapterId;
        Number = chapter.Number;
        Title = chapter.Title;
        Summary = chapter.Summary;
        State = progress.State;
        Action = progress.Action;
        AttemptCount = progress.AttemptCount;
        ConceptsChecked = progress.ConceptsChecked;
        ConceptCount = progress.ConceptCount;
    }

    public string ChapterId { get; }

    public int Number { get; }

    public string Title { get; }

    public string Summary { get; }

    public ChapterState State { get; }

    public ChapterAction Action { get; }

    public int AttemptCount { get; }

    public int ConceptsChecked { get; }

    public int? ConceptCount { get; }
}
