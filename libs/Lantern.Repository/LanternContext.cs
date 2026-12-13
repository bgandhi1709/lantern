using System.Text;
using Lantern.Repository.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Lantern.Repository;

internal sealed class LanternContext(DbContextOptions<LanternContext> options) : DbContext(options)
{
    private static readonly ValueConverter<DateTimeOffset, DateTimeOffset> Utc = new(time => time.ToUniversalTime(), time => time);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<FamilyEntity>(family =>
        {
            family.ToTable("family").HasKey(row => row.FamilyId);
        });

        modelBuilder.Entity<ParentEntity>(parent =>
        {
            parent.ToTable("parent").HasKey(row => row.ParentId);
            parent.Property(row => row.Name).HasColumnName("name_enc");
            parent.Property(row => row.Email).HasColumnName("email_enc");
        });

        modelBuilder.Entity<ChildEntity>(child =>
        {
            child.ToTable("child").HasKey(row => new { row.FamilyId, row.ChildId });
            child.Property(row => row.Name).HasColumnName("name_enc");
            child.Property(row => row.School).HasColumnName("school_enc");
            child.Property(row => row.BirthYear).HasColumnName("birth_year_enc");
        });

        modelBuilder.Entity<ChapterAttemptEntity>(attempt =>
        {
            attempt.ToTable("chapter_attempt").HasKey(row => new { row.FamilyId, row.ChildId, row.ClassLevel, row.ChapterId, row.AttemptNumber });
        });

        modelBuilder.Entity<ConceptDoneEntity>(done =>
        {
            done.ToTable("attempt_concept_done")
                .HasKey(row => new { row.FamilyId, row.ChildId, row.ClassLevel, row.ChapterId, row.AttemptNumber, row.ConceptId });
        });

        modelBuilder.Entity<ChapterCheckEntity>(check =>
        {
            check.ToTable("chapter_check")
                .HasKey(row => new { row.FamilyId, row.ChildId, row.ClassLevel, row.ChapterId, row.AttemptNumber, row.CheckId });
        });

        modelBuilder.Entity<ChapterProgressEntity>(progress =>
        {
            progress.ToView("chapter_progress").HasNoKey();
        });

        modelBuilder.Entity<ActionEntity>(action =>
        {
            action.ToTable("action_ledger").HasKey(row => new { row.ActionType, row.ActionId });
        });

        modelBuilder.Entity<ActionDoneEntity>(done =>
        {
            done.ToTable("action_done").HasKey(row => new { row.ActionType, row.ActionId, row.Subscriber });
        });

        foreach (var property in modelBuilder.Model.GetEntityTypes().SelectMany(entity => entity.GetProperties()))
        {
            if (property.GetColumnName() == property.Name)
            {
                property.SetColumnName(SnakeCase(property.Name));
            }

            if (Nullable.GetUnderlyingType(property.ClrType) == typeof(DateTimeOffset) || property.ClrType == typeof(DateTimeOffset))
            {
                property.SetValueConverter(Utc);
            }
        }
    }

    private static string SnakeCase(string name)
    {
        var column = new StringBuilder(name.Length + 8);
        foreach (var letter in name)
        {
            if (char.IsUpper(letter) && column.Length > 0)
            {
                column.Append('_');
            }

            column.Append(char.ToLowerInvariant(letter));
        }

        return column.ToString();
    }
}
