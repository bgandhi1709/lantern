using Lantern.Core.Constants;
using Lantern.Core.Exceptions;
using Lantern.Core.Models;
using Lantern.Core.Repository;
using Lantern.Core.Service;
using MapsterMapper;

namespace Lantern.Base.Services;

internal sealed class SubjectService(
    IServiceBase<Child> children,
    IServiceBase<Family> families,
    IContentRepository content,
    IBoardMediaStore media,
    IProgressRepository progress,
    IPageCalculator pages,
    IMapper mapper
) : ISubjectService
{
    private const int MaxSearchLength = 64;

    public async Task<Page<Subject>> SubjectsAsync(Guid childId, int? limit, string cursor, CancellationToken cancellationToken)
    {
        var child = await ActiveChildAsync(childId, cancellationToken);

        return pages.Slice(mapper.Map<IReadOnlyList<Subject>>((await ClassAsync(child, cancellationToken)).Subjects), limit, cursor);
    }

    public async Task<SubjectChapters> ChaptersAsync(Guid childId, string subjectId, string query, int? limit, string cursor, CancellationToken cancellationToken)
    {
        var search = query?.Trim();
        if (search?.Length > MaxSearchLength)
        {
            throw new LanternException(LanternErrorCode.InvalidSearch);
        }

        var child = await ActiveChildAsync(childId, cancellationToken);
        var chapters = (await ClassAsync(child, cancellationToken)).ChaptersOf(subjectId) ?? throw new LanternException(LanternErrorCode.SubjectNotFound);

        var worked = (await progress.ChaptersAsync(child.FamilyId, child.ChildId, child.ClassLevel, cancellationToken)).ToDictionary(row => row.ChapterId);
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
        var place = (await ClassAsync(child, cancellationToken)).PlaceOf(chapterId) ?? throw new LanternException(LanternErrorCode.ChapterNotFound);
        var reference = new ChapterRef(child.FamilyId, child.ChildId, child.ClassLevel, chapterId);
        var summary = await progress.ChapterAsync(reference, cancellationToken);
        var history = await progress.AttemptsAsync(reference, cancellationToken);

        return new ChapterAttempts(new ChapterHeader(place, summary), pages.Slice(history, limit, cursor));
    }

    public async Task<ChapterPlan> PlanAsync(Guid childId, string chapterId, CancellationToken cancellationToken)
    {
        var (child, _, place, concepts) = await PlannedChapterAsync(childId, chapterId, cancellationToken);

        return new ChapterPlan(place, child.ClassLevel, concepts);
    }

    public async Task<MediaFile> ConceptMediaAsync(Guid childId, string chapterId, string conceptId, ConceptMedia kind, CancellationToken cancellationToken)
    {
        var (_, board, place, concepts) = await PlannedChapterAsync(childId, chapterId, cancellationToken);
        var concept = concepts.FirstOrDefault(entry => entry.ConceptId == conceptId) ?? throw new LanternException(LanternErrorCode.ConceptNotFound);
        if (!concept.HasVideo)
        {
            throw new LanternException(LanternErrorCode.MediaNotFound);
        }

        return await media.ReadAsync(board, place.Chapter.BookId, place.Chapter.ChapterId, concept.ConceptId, kind, cancellationToken)
            ?? throw new LanternException(LanternErrorCode.MediaNotFound);
    }

    private async Task<(Child Child, BoardType Board, ChapterPlace Place, IReadOnlyList<PlanConcept> Concepts)> PlannedChapterAsync(
        Guid childId,
        string chapterId,
        CancellationToken cancellationToken
    )
    {
        var child = await ActiveChildAsync(childId, cancellationToken);
        var board = (await families.SingleAsync(child.FamilyId, cancellationToken)).Board;
        var place = (await content.ClassAsync(child.FamilyId, board, child.ClassLevel, cancellationToken)).PlaceOf(chapterId) ?? throw new LanternException(LanternErrorCode.ChapterNotFound);
        var concepts =
            await content.PlanAsync(child.FamilyId, board, child.ClassLevel, place.Chapter.ChapterId, cancellationToken) ?? throw new LanternException(LanternErrorCode.PlanNotFound);

        return (child, board, place, concepts);
    }

    private async Task<Child> ActiveChildAsync(Guid childId, CancellationToken cancellationToken)
    {
        var child = await children.SingleAsync(childId, cancellationToken);

        return child.Status == ChildStatus.Deleting ? throw new LanternException(LanternErrorCode.ChildNotFound) : child;
    }

    private async Task<ClassManifest> ClassAsync(Child child, CancellationToken cancellationToken) =>
        await content.ClassAsync(child.FamilyId, (await families.SingleAsync(child.FamilyId, cancellationToken)).Board, child.ClassLevel, cancellationToken);
}
