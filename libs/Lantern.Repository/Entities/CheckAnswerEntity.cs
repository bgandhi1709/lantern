namespace Lantern.Repository.Entities;

internal sealed class CheckAnswerEntity : IChildEntity
{
    public Guid ChildId { get; set; }

    public string PlanId { get; set; }

    public int AttemptNumber { get; set; }

    public string ConceptId { get; set; }

    public int QuestionNumber { get; set; }

    public bool IsRight { get; set; }
}
