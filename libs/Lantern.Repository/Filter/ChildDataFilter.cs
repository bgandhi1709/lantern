using Lantern.Repository.Entities;

namespace Lantern.Repository.Filter;

internal sealed class ChildDataFilter<TEntity>(IBaseDataFilter<ChildEntity> childFilter) : IChildDataFilter<TEntity>
    where TEntity : class, IChildEntity
{
    public IQueryable<TEntity> Implicit(IQueryable<TEntity> rows, IQueryable<ChildEntity> children, Guid familyId)
    {
        var ofFamily = childFilter.Implicit(children, familyId);

        return rows.Where(row => ofFamily.Any(child => child.ChildId == row.ChildId));
    }
}
