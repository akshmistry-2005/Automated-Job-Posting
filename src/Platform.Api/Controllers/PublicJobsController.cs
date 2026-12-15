using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using Platform.Api.Cors;
using Platform.Application.Features.Public;

namespace Platform.Api.Controllers;

[ApiController]
[AllowAnonymous]
[EnableCors(PublicTenantCorsPolicyProvider.PolicyName)]
[Route("api/v1/public")]
public sealed class PublicJobsController : ControllerBase
{
    private readonly IPublicJobsService _publicJobsService;

    public PublicJobsController(IPublicJobsService publicJobsService)
    {
        _publicJobsService = publicJobsService;
    }

    [HttpGet("jobs")]
    public async Task<ActionResult<PublicJobListResponseDto>> ListJobs(
        [FromQuery] string? q,
        [FromQuery] string? department,
        [FromQuery] string? location,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken ct = default)
    {
        SetPublicCacheHeader();
        var result = await _publicJobsService.ListJobsAsync(
            new PublicJobsQuery(q, department, location, page, pageSize),
            ct);
        return Ok(result);
    }

    [HttpGet("jobs/{jobId}")]
    public async Task<ActionResult<PublicJobDetailDto>> GetJobDetail(string jobId, CancellationToken ct = default)
    {
        SetPublicCacheHeader();
        return Ok(await _publicJobsService.GetJobDetailAsync(jobId, ct));
    }

    [HttpGet("sitemap-data")]
    public async Task<ActionResult<PublicSitemapResponseDto>> GetSitemapData(CancellationToken ct = default)
    {
        SetPublicCacheHeader();
        return Ok(await _publicJobsService.GetSitemapDataAsync(ct));
    }

    private void SetPublicCacheHeader()
    {
        Response.Headers.CacheControl = "public, max-age=60";
    }
}
