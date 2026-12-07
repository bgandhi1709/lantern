namespace Lantern.Core.Repository;

public interface IWorkspaceStore
{
    Task RemoveAsync(Guid familyId, Guid childId, CancellationToken cancellationToken);

    /// <summary>Removes the Workspace of every Child of the Family. Safe to repeat.</summary>
    Task RemoveFamilyAsync(Guid familyId, CancellationToken cancellationToken);
}
