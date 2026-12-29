using Lantern.Core.Constants;

namespace Lantern.Core.Models;

public sealed class ChapterHeader
{
    public ChapterHeader(ChapterPlace place, ChapterProgress progress)
    {
        ArgumentNullException.ThrowIfNull(place);
        ArgumentNullException.ThrowIfNull(progress);

        ChapterId = place.Chapter.ChapterId;
        Number = place.Number;
        Title = place.Chapter.Title;
        SubjectId = place.SubjectId;
        SubjectName = place.SubjectName;
        State = progress.State;
        Action = progress.Action;
        AttemptCount = progress.AttemptCount;
        CheckCount = progress.CheckCount;
        ConceptsChecked = progress.ConceptsChecked;
        ConceptCount = progress.ConceptCount;
    }

    public string ChapterId { get; }

    public int Number { get; }

    public string Title { get; }

    public string SubjectId { get; }

    public string SubjectName { get; }

    public ChapterState State { get; }

    public ChapterAction Action { get; }

    public int AttemptCount { get; }

    public int CheckCount { get; }

    public int ConceptsChecked { get; }

    public int? ConceptCount { get; }
}
