using Lantern.Repository.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Lantern.Repository;

internal sealed class LanternContext(DbContextOptions<LanternContext> options) : DbContext(options)
{
    private static readonly ValueConverter<DateTimeOffset, DateTimeOffset> Utc = new(time => time.ToUniversalTime(), time => time);

    private static readonly HashSet<string> VarcharColumns =
    [
        "ActionId",
        "ActionType",
        "Board",
        "ChapterId",
        "ClosedAs",
        "ConceptId",
        "ConsentVersion",
        "PlanId",
        "Status",
        "Subscriber",
        "TraceParent",
        "UidHash",
    ];

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<FamilyEntity>().ToTable("Family").HasKey(row => row.FamilyId);
        modelBuilder.Entity<ParentEntity>().ToTable("Parent").HasKey(row => row.ParentId);
        modelBuilder.Entity<ChildEntity>().ToTable("Child").HasKey(row => row.ChildId);
        modelBuilder.Entity<PlanEntity>().ToTable("Plan").HasKey(row => row.PlanId);
        modelBuilder.Entity<PlanProgressEntity>().ToTable("PlanProgress").HasKey(row => new { row.ChildId, row.PlanId });
        modelBuilder.Entity<AttemptProgressEntity>().ToTable("AttemptProgress").HasKey(row => new { row.ChildId, row.PlanId, row.AttemptNumber });
        modelBuilder.Entity<ConceptProgressEntity>().ToTable("ConceptProgress").HasKey(row => new { row.ChildId, row.PlanId, row.AttemptNumber, row.ConceptId });
        modelBuilder.Entity<CheckAnswerEntity>()
            .ToTable("CheckAnswer")
            .HasKey(row => new { row.ChildId, row.PlanId, row.AttemptNumber, row.ConceptId, row.QuestionNumber });
        modelBuilder.Entity<ActionEntity>().ToTable("ActionLedger").HasKey(row => new { row.ActionType, row.ActionId });
        modelBuilder.Entity<ActionDoneEntity>().ToTable("ActionDone").HasKey(row => new { row.ActionType, row.ActionId, row.Subscriber });

        foreach (var property in modelBuilder.Model.GetEntityTypes().SelectMany(entity => entity.GetProperties()))
        {
            if (VarcharColumns.Contains(property.Name))
            {
                property.SetIsUnicode(false);
            }

            if (Nullable.GetUnderlyingType(property.ClrType) == typeof(DateTimeOffset) || property.ClrType == typeof(DateTimeOffset))
            {
                property.SetValueConverter(Utc);
            }
        }
    }
}
