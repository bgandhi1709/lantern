using System.Collections.Concurrent;
using Lantern.Core.Constants;
using Lantern.Core.Exceptions;
using Lantern.Core.Models;
using Lantern.Core.Repository;
using Lantern.Core.Service;
using Lantern.Core.Storage;
using MapsterMapper;

namespace Lantern.Base.Services;

internal sealed class SubjectService(
    IServiceBase<Child> children,
    IServiceBase<Family> families,
    IContentRepository content,
    IBoardMediaStore boardMedia,
    IPlanProgressRepository progress,
    IPageCalculator pages,
    ContentLayout layout,
    IMapper mapper
) : ISubjectService
{
    private const int MaxSearchLength = 64;
    private const int PlanReadsAtOnce = 4;

    public async Task<Page<Subject>> SubjectsAsync(Guid childId, int? limit, string cursor, CancellationToken cancellationToken)
    {
        var child = await ActiveChildAsync(childId, cancellationToken);

        return pages.Slice(mapper.Map<IReadOnlyList<Subject>>((await ClassAsync(child, await BoardAsync(child, cancellationToken), cancellationToken)).Subjects), limit, cursor);
    }

    public async Task<SubjectChapters> ChaptersAsync(Guid childId, string subjectId, string query, int? limit, string cursor, CancellationToken cancellationToken)
    {
        var search = query?.Trim();
        if (search?.Length > MaxSearchLength)
        {
            throw new LanternException(LanternErrorCode.InvalidSearch);
        }

        var child = await ActiveChildAsync(childId, cancellationToken);
        var board = await BoardAsync(child, cancellationToken);
        var manifest = await ClassAsync(child, board, cancellationToken);
        var chapters = manifest.ChaptersOf(subjectId) ?? throw new LanternException(LanternErrorCode.SubjectNotFound);

        var attempts = await progress.AttemptsAsync(child.FamilyId, child.ChildId, [.. chapters.Select(chapter => chapter.ChapterId)], cancellationToken);
        var worked = await WorkedAsync(child, board, attempts, cancellationToken);
        IReadOnlyList<ChapterEntry> entries =
        [
            .. chapters.Select((chapter, index) => new ChapterEntry(chapter.WithNumber(index + 1), worked.GetValueOrDefault(chapter.ChapterId))),
        ];
        IReadOnlyList<ChapterEntry> matching = string.IsNullOrEmpty(search)
            ? entries
            : [.. entries.Where(entry => entry.Title.Contains(search, StringComparison.OrdinalIgnoreCase))];

        return new SubjectChapters(pages.Slice(matching, limit, cursor), new SubjectProgress(entries));
    }

    public async Task<ChapterAttempts> AttemptsAsync(Guid childId, string chapterId, int? limit, string cursor, CancellationToken cancellationToken)
    {
        var child = await ActiveChildAsync(childId, cancellationToken);
        var board = await BoardAsync(child, cancellationToken);
        var place = (await ClassAsync(child, board, cancellationToken)).PlaceOf(chapterId) ?? throw new LanternException(LanternErrorCode.ChapterNotFound);
        var attempts = await progress.AttemptsAsync(child.FamilyId, child.ChildId, [chapterId], cancellationToken);
        IReadOnlyList<ChapterPlan.PlanConcept> concepts =
            attempts.Count == 0 ? [] : await content.PlanAsync(child.FamilyId, board, child.ClassLevel, chapterId, cancellationToken);
        var summary = attempts.Count == 0 ? null : new ChapterProgress(attempts, concepts.Count);

        return new ChapterAttempts(new ChapterHeader(place, summary), pages.Slice(History(attempts, concepts), limit, cursor));
    }

    public async Task<ChapterPlan> PlanAsync(Guid childId, string chapterId, CancellationToken cancellationToken)
    {
        var child = await ActiveChildAsync(childId, cancellationToken);
        var board = await BoardAsync(child, cancellationToken);
        var place = (await ClassAsync(child, board, cancellationToken)).PlaceOf(chapterId) ?? throw new LanternException(LanternErrorCode.ChapterNotFound);
        var concepts = await content.PlanAsync(child.FamilyId, board, child.ClassLevel, place.Chapter.ChapterId, cancellationToken);

        return new ChapterPlan(board, place, layout.PlanDocumentId(place.Chapter.ChapterId), child.ClassLevel, concepts);
    }

    public async Task<MediaFile> ConceptMediaAsync(Guid childId, string chapterId, string conceptId, ConceptMedia media, CancellationToken cancellationToken)
    {
        var plan = await PlanAsync(childId, chapterId, cancellationToken);
        var concept = plan.Concepts.FirstOrDefault(entry => entry.ConceptId == conceptId) ?? throw new LanternException(LanternErrorCode.ConceptNotFound);
        if (!concept.HasVideo)
        {
            throw new LanternException(LanternErrorCode.MediaNotFound);
        }

        return await boardMedia.ReadAsync(new ConceptMediaRef(plan.Board, plan.BookId, plan.ChapterId, concept.ConceptId, media), cancellationToken);
    }

    public void ForgetFamily(Guid familyId) => content.ForgetFamily(familyId);

    private async Task<Child> ActiveChildAsync(Guid childId, CancellationToken cancellationToken)
    {
        var child = await children.SingleAsync(childId, cancellationToken);

        return child.Status == ChildStatus.Deleting ? throw new LanternException(LanternErrorCode.ChildNotFound) : child;
    }

    private async Task<IReadOnlyDictionary<string, ChapterProgress>> WorkedAsync(
        Child child,
        BoardType board,
        IReadOnlyList<AttemptProgress> attempts,
        CancellationToken cancellationToken
    )
    {
        var worked = new ConcurrentDictionary<string, ChapterProgress>();
        await Parallel.ForEachAsync(
            attempts.GroupBy(attempt => attempt.ChapterId),
            new ParallelOptions { MaxDegreeOfParallelism = PlanReadsAtOnce, CancellationToken = cancellationToken },
            async (chapter, token) =>
            {
                var concepts = await content.PlanAsync(child.FamilyId, board, child.ClassLevel, chapter.Key, token);
                worked[chapter.Key] = new ChapterProgress([.. chapter], concepts.Count);
            }
        );

        return worked;
    }

    private static IReadOnlyList<Attempt> History(IReadOnlyList<AttemptProgress> attempts, IReadOnlyList<ChapterPlan.PlanConcept> concepts)
    {
        var names = concepts.ToDictionary(concept => concept.ConceptId, concept => concept.Name);

        return
        [
            .. attempts
                .Select((attempt, index) => new Attempt
                {
                    AttemptNumber = index + 1,
                    PlannedAt = attempt.StartedAt,
                    ConceptCount = concepts.Count,
                    ConceptsDone = attempt.ConceptsTaught,
                    Checks = ChecksOf(attempt, names),
                })
                .Reverse(),
        ];
    }

    private static IReadOnlyList<Check> ChecksOf(AttemptProgress attempt, Dictionary<string, string> names) =>
        attempt.CheckedAt is { } takenAt
            ?
            [
                new Check
                {
                    CheckId = $"{attempt.PlanId}:{attempt.AttemptNumber}",
                    CheckNumber = 1,
                    TakenAt = takenAt,
                    Right = attempt.Answers.Count(answer => answer.IsRight),
                    Of = attempt.Answers.Count,
                    Results =
                    [
                        .. attempt.Answers.Select(answer => new CheckedConcept
                        {
                            ConceptId = answer.ConceptId,
                            Title = names[answer.ConceptId],
                            Right = answer.IsRight,
                        }),
                    ],
                },
            ]
            : [];

    private Task<ClassManifest> ClassAsync(Child child, BoardType board, CancellationToken cancellationToken) =>
        content.ClassAsync(child.FamilyId, board, child.ClassLevel, cancellationToken);

    private async Task<BoardType> BoardAsync(Child child, CancellationToken cancellationToken) => (await families.SingleAsync(child.FamilyId, cancellationToken)).Board;
}
