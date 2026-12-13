using Lantern.Core.Constants;
using Lantern.Core.Exceptions;
using Lantern.Core.Models;
using Lantern.Core.Repository;
using Lantern.Core.Security;
using Lantern.Repository.Entities;
using Lantern.Repository.Filter;
using Lantern.Repository.UnitOfWork;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;

namespace Lantern.Repository;

internal sealed class FamilyRepository(
    IUnitOfWork<FamilyEntity> unitOfWork,
    IUnitOfWork<ParentEntity> parents,
    IUnitOfWork<ChildEntity> childRows,
    IBaseDataFilter<FamilyEntity> filter,
    IBaseDataFilter<ParentEntity> parentFilter,
    ICryptoService crypto,
    IMapper mapper
) : BaseRepository<Family, FamilyEntity>(unitOfWork, filter, mapper), IFamilyRepository
{
    protected override LanternErrorCode NotFoundCode => LanternErrorCode.FamilyNotFound;

    protected override IQueryable<FamilyEntity> WithId(IQueryable<FamilyEntity> rows, Guid id) => rows.Where(row => row.FamilyId == id);

    public async Task<Parent> FindParentAsync(string uid, CancellationToken cancellationToken) =>
        await ProfileOf(uid).SingleOrDefaultAsync(cancellationToken) is { } profile ? Mapper.Map<Parent>(profile) : null;

    public async Task RegisterAsync(
        string uid,
        Family family,
        Parent parent,
        IReadOnlyList<Child> children,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(family);
        ArgumentNullException.ThrowIfNull(parent);
        ArgumentNullException.ThrowIfNull(children);

        if (await ProfileOf(uid).AnyAsync(cancellationToken))
        {
            throw new LanternException(LanternErrorCode.AlreadyRegistered);
        }

        var profile = Mapper.Map<ParentEntity>(parent);
        profile.FamilyId = family.FamilyId;
        profile.UidHash = crypto.Hash(uid);

        await UnitOfWork.TransactionAsync(
            async () =>
            {
                if (!await UnitOfWork.TryAddAsync(Mapper.Map<FamilyEntity>(family), cancellationToken))
                {
                    throw new LanternException(LanternErrorCode.FamilyIdTaken);
                }

                if (!await parents.TryAddAsync(profile, cancellationToken))
                {
                    throw new LanternException(LanternErrorCode.AlreadyRegistered);
                }

                await childRows.AddAsync(Mapper.Map<List<ChildEntity>>(children), cancellationToken);
            },
            cancellationToken
        );
    }

    public Task RemoveParentsAsync(Guid familyId, CancellationToken cancellationToken) =>
        parents.RemoveAsync(parentFilter.Implicit(parents.EmptyQueryable, familyId), cancellationToken);

    public async Task EraseAsync(Guid familyId, CancellationToken cancellationToken)
    {
        await RemoveParentsAsync(familyId, cancellationToken);
        await UnitOfWork.UpdateAsync(Implicit(familyId), row => row.SetProperty(family => family.RecoveryWrappedKey, string.Empty), cancellationToken);
        await RemoveAsync(familyId, familyId, cancellationToken);
    }

    private IQueryable<ParentEntity> ProfileOf(string uid)
    {
        var uidHash = crypto.Hash(uid);

        return parents.EmptyQueryable.Where(profile => profile.UidHash == uidHash);
    }
}
