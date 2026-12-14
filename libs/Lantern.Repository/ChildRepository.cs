using Lantern.Core.Constants;
using Lantern.Core.Exceptions;
using Lantern.Core.Models;
using Lantern.Core.Repository;
using Lantern.Repository.Entities;
using Lantern.Repository.Filter;
using Lantern.Repository.UnitOfWork;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;

namespace Lantern.Repository;

internal sealed class ChildRepository(
    IUnitOfWork<ChildEntity> unitOfWork,
    IUnitOfWork<FamilyEntity> families,
    IBaseDataFilter<ChildEntity> filter,
    IBaseDataFilter<FamilyEntity> familyFilter,
    IMapper mapper
) : BaseRepository<Child, ChildEntity>(unitOfWork, filter, mapper), IChildRepository
{
    private static readonly string Active = nameof(ChildStatus.Active);

    private static readonly string Deleting = nameof(ChildStatus.Deleting);

    protected override LanternErrorCode NotFoundCode => LanternErrorCode.ChildNotFound;

    protected override IQueryable<ChildEntity> WithId(IQueryable<ChildEntity> rows, Guid id) => rows.Where(row => row.ChildId == id);

    public override async Task<IReadOnlyList<Child>> CollectionAsync(Guid familyId, CancellationToken cancellationToken) =>
        Mapper.Map<List<Child>>(await Implicit(familyId).OrderBy(child => child.Position).ToListAsync(cancellationToken));

    public override async Task<Child> AddAsync(Child instance, CancellationToken cancellationToken) =>
        (await AddOrGetAsync(instance, cancellationToken)).Child;

    public async Task<(Child Child, bool Created)> AddOrGetAsync(Child instance, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(instance);
        (Child Child, bool Created) result = (instance, true);

        await UnitOfWork.TransactionAsync(
            async () =>
            {
                if (!await families.LockAsync(familyFilter.Implicit(families.EmptyQueryable, instance.FamilyId), family => family.CreatedAt, cancellationToken))
                {
                    throw new LanternException(LanternErrorCode.FamilyNotFound);
                }

                var stored = await Implicit(instance.FamilyId).ToListAsync(cancellationToken);

                if (stored.Find(child => child.ChildId == instance.ChildId) is { } existing)
                {
                    result = existing.Status == Deleting ? throw new LanternException(LanternErrorCode.ChildDeleting) : (Mapper.Map<Child>(existing), false);
                    return;
                }

                if (stored.Count(child => child.Status == Active) >= Child.MaxPerFamily)
                {
                    throw new LanternException(LanternErrorCode.ChildLimitReached);
                }

                instance.Position = stored.Select(child => child.Position).DefaultIfEmpty(-1).Max() + 1;
                instance.Status = ChildStatus.Active;

                if (!await UnitOfWork.TryAddAsync(Mapper.Map<ChildEntity>(instance), cancellationToken))
                {
                    throw new LanternException(LanternErrorCode.ChildIdTaken);
                }
            },
            cancellationToken
        );

        return result;
    }

    public override async Task<Child> UpdateAsync(Child instance, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(instance);

        var changed = await UnitOfWork.UpdateAsync(
            WithId(Implicit(instance.FamilyId), instance.ChildId).Where(child => child.Status == Active),
            row => row
                .SetProperty(child => child.Name, instance.Name)
                .SetProperty(child => child.School, instance.School)
                .SetProperty(child => child.BirthYear, instance.BirthYear),
            cancellationToken
        );

        return changed == 0
            ? throw new LanternException(LanternErrorCode.ChildNotFound)
            : await SingleAsync(instance.FamilyId, instance.ChildId, cancellationToken);
    }

    public Task MarkDeletingAsync(Guid familyId, Guid childId, CancellationToken cancellationToken) =>
        UnitOfWork.UpdateAsync(WithId(Implicit(familyId), childId), row => row.SetProperty(child => child.Status, Deleting), cancellationToken);

    public async Task<ChildStatus?> StatusAsync(Guid familyId, Guid childId, CancellationToken cancellationToken) =>
        await WithId(Implicit(familyId), childId).Select(child => child.Status).SingleOrDefaultAsync(cancellationToken) is { } status
            ? Enum.Parse<ChildStatus>(status)
            : null;
}
