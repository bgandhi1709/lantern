using Lantern.Core.Constants;
using Lantern.Core.Models;

namespace Lantern.Base.Services;

public interface ISubjectService
{
    Task<Page<Subject>> SubjectsAsync(Guid childId, int? limit, string cursor, CancellationToken cancellationToken);

    Task<ChapterAttempts> AttemptsAsync(Guid childId, string chapterId, int? limit, string cursor, CancellationToken cancellationToken);

    Task<ChapterPlan> PlanAsync(Guid childId, string chapterId, CancellationToken cancellationToken);

    Task<MediaFile> ConceptMediaAsync(Guid childId, string chapterId, string conceptId, ConceptMedia media, CancellationToken cancellationToken);

    Task<SubjectChapters> ChaptersAsync(Guid childId, string subjectId, string query, int? limit, string cursor, CancellationToken cancellationToken);

    void ForgetFamily(Guid familyId);
}
