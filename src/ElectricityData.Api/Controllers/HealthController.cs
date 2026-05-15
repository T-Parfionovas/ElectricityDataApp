using ElectricityData.Api.Responses;
using ElectricityData.Application.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ElectricityData.Api.Controllers;

[ApiController]
[AllowAnonymous]
[Route("health")]
[Produces("application/json")]
public sealed class HealthController(IUnitOfWork unitOfWork) : ControllerBase
{
    [HttpGet(Name = "Health")]
    [ProducesResponseType(typeof(HealthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<HealthResponse>> GetAsync(CancellationToken cancellationToken)
    {
        if (!await unitOfWork.CanConnectAsync(cancellationToken))
        {
            return Problem(
                title: "Database is unavailable",
                statusCode: StatusCodes.Status503ServiceUnavailable);
        }

        var aggregateRows = await unitOfWork.ElectricityAggregates.CountAsync(cancellationToken);
        var latestImport = (await unitOfWork.ImportRuns.GetLatestAsync(1, cancellationToken)).FirstOrDefault();

        return Ok(new HealthResponse(
            "ok",
            "reachable",
            aggregateRows,
            latestImport?.Status.ToString(),
            latestImport?.FinishedAtUtc));
    }
}
