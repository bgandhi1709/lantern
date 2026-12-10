using Lantern.Repository.Entities;

namespace Lantern.Repository.Filter;

internal class BaseDataFilter<TEntity> : IBaseDataFilter<TEntity>
    where TEntity : class, IFamilyEntity
{
    public virtual IQueryable<TEntity> Implicit(IQueryable<TEntity> rows, Guid familyId) =>
        familyId == Guid.Empty
            ? throw new ArgumentException("A query on Family data needs the Family id.", nameof(familyId))
            : rows.Where(row => row.FamilyId == familyId);
}
