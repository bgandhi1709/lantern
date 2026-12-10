using System.ComponentModel.DataAnnotations;

namespace Lantern.Core.Configuration;

public sealed class SqlOptions
{
    public const string SectionName = "Sql";

    [Required]
    public string ConnectionString { get; set; } = string.Empty;
}
