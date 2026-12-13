using Lantern.Core.Models;

namespace Lantern.Core.Repository;

public interface IFamilyRepository : IRepositoryBase<Family>
{
    Task<Parent> FindParentAsync(string uid, CancellationToken cancellationToken);

    /// <exception cref="Core.Exceptions.LanternException">(<c>AlreadyRegistered</c>) The uid already has a profile.</exception>
    /// <exception cref="Core.Exceptions.LanternException">(<c>FamilyIdTaken</c>) A Family with this id already exists.</exception>
    Task RegisterAsync(string uid, Family family, Parent parent, IReadOnlyList<Child> children, CancellationToken cancellationToken);

    /// <summary>
    /// Deletes the profile of every Parent of the Family, so none of them is registered any more. A profile that already
    /// belongs to a new Family is kept. Safe to repeat.
    /// </summary>
    Task RemoveParentsAsync(Guid familyId, CancellationToken cancellationToken);

    Task EraseAsync(Guid familyId, CancellationToken cancellationToken);
}
