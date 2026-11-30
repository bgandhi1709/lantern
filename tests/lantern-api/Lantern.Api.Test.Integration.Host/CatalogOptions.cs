using System.ComponentModel.DataAnnotations;

namespace Lantern.Api.Test.Integration.Host;

internal sealed class CatalogOptions
{
    public const string SectionName = "Catalog";

    [Required]
    public string NcertContainer { get; set; } = string.Empty;

    [Required]
    public string SscContainer { get; set; } = string.Empty;
}
