using Lantern.Core.Models;

namespace Lantern.Repository.Documents;

internal sealed class CheckDocument
{
    public string Id { get; set; }

    public Guid ChildId { get; set; }

    public Guid CheckId { get; set; }

    public CheckPaper.CreatedSection Created { get; set; }

    public CheckPaper.AnsweredSection Answered { get; set; }

    public CheckPaper.AssessedSection Assessed { get; set; }

    public CheckPaper.ReviewedSection Reviewed { get; set; }

}
