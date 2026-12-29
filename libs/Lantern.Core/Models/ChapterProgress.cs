using Lantern.Core.Constants;

namespace Lantern.Core.Models;

public sealed class ChapterProgress(IReadOnlyList<AttemptProgress> attempts, int? conceptCount)
{
    private readonly AttemptProgress latest = attempts.Count == 0 ? null : attempts[^1];

    public int AttemptCount { get; } = attempts.Count;

    public int CheckCount { get; } = attempts.Count(attempt => attempt.CheckedAt is not null);

    public int? ConceptCount { get; } = conceptCount;

    public int ConceptsChecked => latest?.ConceptsChecked ?? 0;

    public ChapterState State => latest is null ? ChapterState.NotStarted : latest.CheckedAt is null ? ChapterState.Planned : ChapterState.Checked;

    public ChapterAction Action =>
        latest is null ? ChapterAction.Plan
        : ConceptCount > 0 && ConceptsChecked >= ConceptCount ? ChapterAction.OpenPlan
        : ChapterAction.Continue;
}
