using System.ComponentModel.DataAnnotations;

namespace Lantern.Api.Models;

public sealed class ProgressStartRequest
{
    [Required]
    [StringLength(128)]
    public string ContentId { get; set; }
}
