using Lantern.Repository.Entities;

namespace Lantern.Repository.Filter;

internal interface IBaseDataFilter<TEntity>
    where TEntity : class, IFamilyEntity
{
    IQueryable<TEntity> Implicit(IQueryable<TEntity> rows, Guid familyId);
}
