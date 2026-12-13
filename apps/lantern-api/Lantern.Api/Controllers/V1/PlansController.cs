using Asp.Versioning;
using Lantern.Api.Configuration;
using Lantern.Api.Models;
using Lantern.Base.Services;
using Lantern.Core.Constants;
using MapsterMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Lantern.Api.Controllers.V1;

[ApiController]
[Authorize]
[ApiVersion("1.0")]
[Route("v1/children/{childId:guid}/chapters/{chapterId:maxlength(64)}")]
[EnableRateLimiting(RateLimits.Children)]
public sealed class PlansController(ISubjectService subjects, IMapper mapper) : ControllerBase
{
    private const string NoStore = "no-store";

    [HttpGet("plan")]
    public async Task<ActionResult<ChapterPlanModel>> Get(Guid childId, string chapterId, CancellationToken cancellationToken) =>
        Ok(mapper.Map<ChapterPlanModel>(await subjects.PlanAsync(childId, chapterId, cancellationToken)));

    [HttpGet("concepts/{conceptId:maxlength(64)}/video")]
    public Task<IActionResult> Video(Guid childId, string chapterId, string conceptId, CancellationToken cancellationToken) =>
        MediaAsync(childId, chapterId, conceptId, ConceptMedia.Video, cancellationToken);

    [HttpGet("concepts/{conceptId:maxlength(64)}/poster")]
    public Task<IActionResult> Poster(Guid childId, string chapterId, string conceptId, CancellationToken cancellationToken) =>
        MediaAsync(childId, chapterId, conceptId, ConceptMedia.Poster, cancellationToken);

    private async Task<IActionResult> MediaAsync(Guid childId, string chapterId, string conceptId, ConceptMedia kind, CancellationToken cancellationToken)
    {
        var file = await subjects.ConceptMediaAsync(childId, chapterId, conceptId, kind, cancellationToken);
        Response.Headers.CacheControl = NoStore;

        return File(file.Content.ToArray(), file.ContentType, enableRangeProcessing: true);
    }
}
