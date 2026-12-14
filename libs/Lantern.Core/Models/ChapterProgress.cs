using Lantern.Core.Constants;

namespace Lantern.Core.Models;

public sealed class ChapterProgress(IReadOnlyList<AttemptProgress> attempts, int conceptCount)
{
    private readonly AttemptProgress latest = attempts[^1];

    public int AttemptCount { get; } = attempts.Count;

    public int CheckCount { get; } = attempts.Count(attempt => attempt.CheckedAt is not null);

    public int ConceptCount { get; } = conceptCount;

    public int ConceptsDone => latest.ConceptsTaught;

    public ChapterState State => ChapterStates.Of(latest.CheckedAt is null ? 0 : 1, ConceptsDone, ConceptCount);
}
