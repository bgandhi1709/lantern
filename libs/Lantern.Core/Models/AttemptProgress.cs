namespace Lantern.Core.Models;

public sealed class AttemptProgress
{
    public string ChapterId { get; set; }

    public string PlanId { get; set; }

    public int AttemptNumber { get; set; }

    public bool Open { get; set; }

    public DateTimeOffset StartedAt { get; set; }

    public DateTimeOffset? CheckedAt { get; set; }

    public IReadOnlyList<CheckAnswer> Answers { get; set; } = [];

    public int ConceptsChecked { get; set; }

    public bool Checked(string conceptId) => Answers.Any(answer => answer.ConceptId == conceptId);
}
