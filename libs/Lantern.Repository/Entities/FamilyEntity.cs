namespace Lantern.Repository.Entities;

internal sealed class FamilyEntity : IFamilyEntity
{
    public Guid FamilyId { get; set; }

    public string Region { get; set; }

    public string Board { get; set; }

    public string RecoveryWrappedKey { get; set; }

    public string RecoverySalt { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
