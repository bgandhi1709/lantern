using System.ComponentModel.DataAnnotations;

namespace Lantern.Api.Models;

public sealed class PlanStartRequest
{
    [Required]
    [StringLength(128)]
    public string PlanId { get; set; }
}
