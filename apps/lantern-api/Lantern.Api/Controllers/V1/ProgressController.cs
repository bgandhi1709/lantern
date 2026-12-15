using Asp.Versioning;
using Lantern.Api.Configuration;
using Lantern.Api.Models;
using Lantern.Base.Services;
using MapsterMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Lantern.Api.Controllers.V1;

[ApiController]
[Authorize]
[ApiVersion("1.0")]
[Route("v1/children/{childId:guid}/chapters/{chapterId:maxlength(64)}/progress/{kind:maxlength(64)}")]
[EnableRateLimiting(RateLimits.Children)]
public sealed class ProgressController(IProgressService progress, IMapper mapper) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ProgressModel>> Get(Guid childId, string chapterId, string kind, CancellationToken cancellationToken) =>
        Ok(mapper.Map<ProgressModel>(await progress.OfAsync(kind, childId, chapterId, cancellationToken)));

    [HttpPost]
    [RequestSizeLimit(1024)]
    public async Task<ActionResult<ProgressModel>> Start(
        Guid childId,
        string chapterId,
        string kind,
        ProgressStartRequest request,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(request);

        return Ok(mapper.Map<ProgressModel>(await progress.StartAsync(kind, childId, chapterId, request.Id, cancellationToken)));
    }
}
