namespace Lantern.Repository.Entities;

internal sealed class ParentEntity : IFamilyEntity
{
    public Guid ParentId { get; set; }

    public Guid FamilyId { get; set; }

    public string UidHash { get; set; }

    public string Name { get; set; }

    public string Email { get; set; }

    public string Language { get; set; }

    public string ConsentVersion { get; set; }

    public DateTimeOffset ConsentAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
