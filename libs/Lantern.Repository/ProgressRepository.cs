using Lantern.Core.Exceptions;
using Lantern.Core.Constants;
using Lantern.Core.Models;
using Lantern.Core.Repository;
using Lantern.Core.Service;
using Lantern.Repository.Entities;
using Lantern.Repository.Filter;
using Lantern.Repository.UnitOfWork;
using Microsoft.EntityFrameworkCore;

namespace Lantern.Repository;

internal sealed class ProgressRepository(
    IUnitOfWork<ChapterProgressEntity> chapters,
    IUnitOfWork<ChapterAttemptEntity> attempts,
    IUnitOfWork<ConceptDoneEntity> conceptsDone,
    IUnitOfWork<ChapterCheckEntity> checks,
    IBaseDataFilter<ChapterProgressEntity> chapterFilter,
    IBaseDataFilter<ChapterAttemptEntity> attemptFilter,
    IBaseDataFilter<ConceptDoneEntity> conceptDoneFilter,
    IBaseDataFilter<ChapterCheckEntity> checkFilter,
    IJsonService json
) : IProgressRepository
{
    private const int MaxStartAttempts = 12;

    public async Task<IReadOnlyList<ChapterProgress>> ChaptersAsync(Guid familyId, Guid childId, int classLevel, CancellationToken cancellationToken) =>
        [
            .. (await chapterFilter.Implicit(chapters.EmptyQueryable, familyId)
                .Where(row => row.ChildId == childId && row.ClassLevel == classLevel)
                .ToListAsync(cancellationToken)).Select(ToModel),
        ];

    public async Task<ChapterProgress> ChapterAsync(ChapterRef chapter, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(chapter);

        var row = await chapterFilter.Implicit(chapters.EmptyQueryable, chapter.FamilyId)
            .Where(row => row.ChildId == chapter.ChildId && row.ClassLevel == chapter.ClassLevel && row.ChapterId == chapter.ChapterId)
            .SingleOrDefaultAsync(cancellationToken);

        return row is null ? null : ToModel(row);
    }

    public async Task<IReadOnlyList<Attempt>> AttemptsAsync(ChapterRef chapter, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(chapter);

        var attemptRows = await AttemptsOf(chapter).OrderByDescending(row => row.AttemptNumber).ToListAsync(cancellationToken);
        var doneCounts = await conceptDoneFilter.Implicit(conceptsDone.EmptyQueryable, chapter.FamilyId)
            .Where(row => row.ChildId == chapter.ChildId && row.ClassLevel == chapter.ClassLevel && row.ChapterId == chapter.ChapterId)
            .GroupBy(row => row.AttemptNumber)
            .Select(group => new { AttemptNumber = group.Key, Count = group.Count() })
            .ToDictionaryAsync(group => group.AttemptNumber, group => group.Count, cancellationToken);
        var checkRows = await ChecksOf(chapter).ToListAsync(cancellationToken);

        return
        [
            .. attemptRows.Select(row => new Attempt
            {
                AttemptNumber = row.AttemptNumber,
                PlannedAt = row.PlannedAt,
                ConceptCount = row.ConceptCount,
                ConceptsDone = doneCounts.GetValueOrDefault(row.AttemptNumber),
                Checks =
                [
                    .. checkRows
                        .Where(check => check.AttemptNumber == row.AttemptNumber)
                        .OrderByDescending(check => check.CheckNumber)
                        .Select(check => new Check
                        {
                            CheckId = check.CheckId,
                            CheckNumber = check.CheckNumber,
                            TakenAt = check.TakenAt,
                            Right = check.RightCount,
                            Of = check.OfCount,
                            Results = json.Deserialize<List<CheckedConcept>>(check.Results),
                        }),
                ],
            }),
        ];
    }

    public async Task StartAttemptAsync(
        ChapterRef chapter,
        Guid planId,
        int conceptCount,
        string contentVersion,
        DateTimeOffset plannedAt,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(chapter);

        for (var attempt = 0; attempt < MaxStartAttempts; attempt++)
        {
            if (await AttemptsOf(chapter).AnyAsync(row => row.PlanId == planId, cancellationToken))
            {
                return;
            }

            var latest = await AttemptsOf(chapter).OrderByDescending(row => row.AttemptNumber).FirstOrDefaultAsync(cancellationToken);

            var started = await attempts.TryAddAsync(
                new ChapterAttemptEntity
                {
                    FamilyId = chapter.FamilyId,
                    ChildId = chapter.ChildId,
                    ClassLevel = chapter.ClassLevel,
                    ChapterId = chapter.ChapterId,
                    AttemptNumber = (latest?.AttemptNumber ?? 0) + 1,
                    PlanId = planId,
                    PlannedAt = plannedAt,
                    ConceptCount = conceptCount,
                    ContentVersion = contentVersion,
                },
                cancellationToken
            );
            if (started)
            {
                return;
            }
        }

        throw new InvalidOperationException("The Chapter's Attempts kept changing while one was being started.");
    }

    public Task MarkConceptDoneAsync(ChapterRef chapter, string conceptId, DateTimeOffset at, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(chapter);

        return attempts.TransactionAsync(
            async () =>
            {
                var latest = await LatestLockedAsync(chapter, cancellationToken);
                var done = conceptDoneFilter.Implicit(conceptsDone.EmptyQueryable, chapter.FamilyId)
                    .Where(row => row.ChildId == chapter.ChildId && row.ClassLevel == chapter.ClassLevel && row.ChapterId == chapter.ChapterId)
                    .Where(row => row.AttemptNumber == latest.AttemptNumber);
                if (await done.AnyAsync(row => row.ConceptId == conceptId, cancellationToken))
                {
                    return;
                }

                if (await done.CountAsync(cancellationToken) >= latest.ConceptCount)
                {
                    throw new LanternException(LanternErrorCode.ConceptsAllDone);
                }

                await conceptsDone.AddAsync(
                    new ConceptDoneEntity
                    {
                        FamilyId = chapter.FamilyId,
                        ChildId = chapter.ChildId,
                        ClassLevel = chapter.ClassLevel,
                        ChapterId = chapter.ChapterId,
                        AttemptNumber = latest.AttemptNumber,
                        ConceptId = conceptId,
                        DoneAt = at,
                    },
                    cancellationToken
                );
            },
            cancellationToken
        );
    }

    public Task RecordCheckAsync(
        ChapterRef chapter,
        Guid checkId,
        DateTimeOffset takenAt,
        IReadOnlyList<CheckedConcept> results,
        string contentVersion,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(chapter);
        ArgumentNullException.ThrowIfNull(results);
        if (results.Count == 0)
        {
            throw new ArgumentException("A Check has at least one question.", nameof(results));
        }

        return attempts.TransactionAsync(
            async () =>
            {
                var latest = await LatestLockedAsync(chapter, cancellationToken);
                if (await ChecksOf(chapter).AnyAsync(row => row.CheckId == checkId, cancellationToken))
                {
                    return;
                }

                var ofAttempt = ChecksOf(chapter).Where(row => row.AttemptNumber == latest.AttemptNumber);

                await checks.AddAsync(
                    new ChapterCheckEntity
                    {
                        FamilyId = chapter.FamilyId,
                        ChildId = chapter.ChildId,
                        ClassLevel = chapter.ClassLevel,
                        ChapterId = chapter.ChapterId,
                        AttemptNumber = latest.AttemptNumber,
                        CheckId = checkId,
                        CheckNumber = await ofAttempt.CountAsync(cancellationToken) + 1,
                        TakenAt = takenAt,
                        RightCount = results.Count(result => result.Right),
                        OfCount = results.Count,
                        Results = json.Serialize(results),
                        ContentVersion = contentVersion,
                    },
                    cancellationToken
                );
            },
            cancellationToken
        );
    }

    private IQueryable<ChapterAttemptEntity> AttemptsOf(ChapterRef chapter) =>
        attemptFilter.Implicit(attempts.EmptyQueryable, chapter.FamilyId)
            .Where(row => row.ChildId == chapter.ChildId && row.ClassLevel == chapter.ClassLevel && row.ChapterId == chapter.ChapterId);

    private IQueryable<ChapterCheckEntity> ChecksOf(ChapterRef chapter) =>
        checkFilter.Implicit(checks.EmptyQueryable, chapter.FamilyId)
            .Where(row => row.ChildId == chapter.ChildId && row.ClassLevel == chapter.ClassLevel && row.ChapterId == chapter.ChapterId);

    private async Task<ChapterAttemptEntity> LatestLockedAsync(ChapterRef chapter, CancellationToken cancellationToken)
    {
        var sql = (FormattableString)$"SELECT * FROM chapter_attempt WITH (UPDLOCK, HOLDLOCK) WHERE family_id = {chapter.FamilyId} AND child_id = {chapter.ChildId} AND class_level = {chapter.ClassLevel} AND chapter_id = {chapter.ChapterId}";
        var locked = attemptFilter.Implicit(attempts.Locked(sql), chapter.FamilyId);

        return await locked.OrderByDescending(row => row.AttemptNumber).FirstOrDefaultAsync(cancellationToken)
            ?? throw new LanternException(LanternErrorCode.ChapterNotPlanned);
    }

    private static ChapterProgress ToModel(ChapterProgressEntity row) =>
        new()
        {
            ChapterId = row.ChapterId,
            AttemptCount = row.AttemptCount,
            LatestAttempt = row.LatestAttempt,
            ConceptCount = row.ConceptCount,
            ConceptsDone = row.ConceptsDone,
            LatestAttemptChecks = row.LatestAttemptChecks,
            CheckCount = row.CheckCount,
            LatestCheckAt = row.LatestCheckAt,
            LatestCheckRight = row.LatestCheckRight,
            LatestCheckOf = row.LatestCheckOf,
            LastActivityAt = row.LastActivityAt,
        };
}
