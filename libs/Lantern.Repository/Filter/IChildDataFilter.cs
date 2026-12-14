using Lantern.Repository.Entities;

namespace Lantern.Repository.Filter;

internal interface IChildDataFilter<TEntity>
    where TEntity : class, IChildEntity
{
    IQueryable<TEntity> Implicit(IQueryable<TEntity> rows, IQueryable<ChildEntity> children, Guid familyId);
}
