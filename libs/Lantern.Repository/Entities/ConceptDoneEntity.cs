namespace Lantern.Repository.Entities;

internal sealed class ConceptDoneEntity : IFamilyEntity
{
    public Guid FamilyId { get; set; }

    public Guid ChildId { get; set; }

    public int ClassLevel { get; set; }

    public string ChapterId { get; set; }

    public int AttemptNumber { get; set; }

    public string ConceptId { get; set; }

    public DateTimeOffset DoneAt { get; set; }
}
