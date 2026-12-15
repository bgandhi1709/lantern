using Asp.Versioning;
using Lantern.Api.Configuration;
using Lantern.Api.Models;
using Lantern.Base.Services;
using Lantern.Core.Constants;
using Lantern.Core.Exceptions;
using MapsterMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Lantern.Api.Controllers.V1;

[ApiController]
[Authorize]
[ApiVersion("1.0")]
[Route("v1/children/{childId:guid}/progress/{kind:maxlength(64)}/{targetId:maxlength(64)}")]
[EnableRateLimiting(RateLimits.Children)]
public sealed class ProgressController(IPlanProgressService plans, IMapper mapper) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ProgressModel>> Get(Guid childId, string targetId, string kind, CancellationToken cancellationToken) =>
        Ok(mapper.Map<ProgressModel>(await PlanOnly(kind).OfAsync(childId, targetId, cancellationToken)));

    [HttpPost]
    [RequestSizeLimit(1024)]
    public async Task<ActionResult<ProgressModel>> Start(
        Guid childId,
        string targetId,
        string kind,
        ProgressStartRequest request,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(request);
        return Ok(mapper.Map<ProgressModel>(await PlanOnly(kind).StartAsync(childId, targetId, request.ContentId, cancellationToken)));
    }

    private IPlanProgressService PlanOnly(string kind) =>
        kind == ProgressKind.Plan ? plans : throw new LanternException(LanternErrorCode.ProgressKindUnknown);
}
