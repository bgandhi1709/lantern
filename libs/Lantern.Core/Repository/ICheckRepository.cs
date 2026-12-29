using Lantern.Core.Models;

namespace Lantern.Core.Repository;

public interface ICheckRepository
{
    Task<CheckPaper> GetAsync(Guid childId, Guid checkId, CancellationToken cancellationToken);

    Task<CheckPaper> CreateAsync(Guid childId, Guid checkId, CheckPaper.CreatedSection created, CancellationToken cancellationToken);

    Task<CheckPaper> AnswerAsync(Guid childId, Guid checkId, CheckPaper.AnsweredSection answered, CancellationToken cancellationToken);

    Task<CheckPaper> AssessAsync(Guid childId, Guid checkId, CheckPaper.AssessedSection assessed, CancellationToken cancellationToken);

    Task<CheckPaper> LockAsync(Guid childId, Guid checkId, CheckPaper.ReviewedSection reviewed, CancellationToken cancellationToken);
}
