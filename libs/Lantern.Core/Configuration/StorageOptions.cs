using System.ComponentModel.DataAnnotations;

namespace Lantern.Core.Configuration;

public sealed class StorageOptions : IValidatableObject
{
    public const string SectionName = "Storage";

    public string ConnectionString { get; set; } = string.Empty;

    public string BlobEndpoint { get; set; } = string.Empty;

    [Required]
    public string WorkspaceContainer { get; set; } = string.Empty;

    [Required]
    public string NcertContainer { get; set; } = string.Empty;

    [Required]
    public string SscContainer { get; set; } = string.Empty;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(ConnectionString) == string.IsNullOrWhiteSpace(BlobEndpoint))
        {
            yield return new ValidationResult(
                "Set exactly one of Storage:ConnectionString or Storage:BlobEndpoint.",
                [nameof(ConnectionString), nameof(BlobEndpoint)]
            );
        }
    }
}
