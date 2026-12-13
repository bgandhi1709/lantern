namespace Lantern.Repository.Entities;

internal sealed class ChildEntity : IFamilyEntity
{
    public Guid FamilyId { get; set; }

    public Guid ChildId { get; set; }

    public string Name { get; set; }

    public string School { get; set; }

    public string BirthYear { get; set; }

    public int ClassLevel { get; set; }

    public int Position { get; set; }

    public string Status { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
