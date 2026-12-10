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

internal abstract class BaseRepository<TModel, TEntity>(
    IUnitOfWork<TEntity> unitOfWork,
    IBaseDataFilter<TEntity> filter,
    IMapper mapper
) : IRepositoryBase<TModel>
    where TModel : class, IFamilyModel
    where TEntity : class, IFamilyEntity
{
    protected IUnitOfWork<TEntity> UnitOfWork => unitOfWork;

    protected IMapper Mapper => mapper;

    protected abstract LanternErrorCode NotFoundCode { get; }

    protected abstract IQueryable<TEntity> WithId(IQueryable<TEntity> rows, Guid id);

    protected IQueryable<TEntity> Implicit(Guid familyId) => filter.Implicit(unitOfWork.EmptyQueryable, familyId);

    public virtual async Task<TModel> SingleOrNullAsync(Guid familyId, Guid id, CancellationToken cancellationToken) =>
        await WithId(Implicit(familyId), id).SingleOrDefaultAsync(cancellationToken) is { } entity ? mapper.Map<TModel>(entity) : null;

    public virtual async Task<TModel> SingleAsync(Guid familyId, Guid id, CancellationToken cancellationToken) =>
        await SingleOrNullAsync(familyId, id, cancellationToken)
        ?? throw new LanternException(NotFoundCode);

    public virtual async Task<IReadOnlyList<TModel>> CollectionAsync(Guid familyId, CancellationToken cancellationToken) =>
        mapper.Map<List<TModel>>(await Implicit(familyId).ToListAsync(cancellationToken));

    public virtual async Task<TModel> AddAsync(TModel instance, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(instance);

        await unitOfWork.AddAsync(mapper.Map<TEntity>(instance), cancellationToken);

        return instance;
    }

    public virtual async Task<TModel> UpdateAsync(TModel instance, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(instance);

        await unitOfWork.UpdateAsync(mapper.Map<TEntity>(instance), cancellationToken);

        return instance;
    }

    public virtual Task RemoveAsync(Guid familyId, Guid id, CancellationToken cancellationToken) =>
        unitOfWork.RemoveAsync(WithId(Implicit(familyId), id), cancellationToken);
}
