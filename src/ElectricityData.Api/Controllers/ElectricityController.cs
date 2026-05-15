using System.Text.RegularExpressions;
using ElectricityData.Api.Responses;
using ElectricityData.Application.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ElectricityData.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/electricity")]
[Produces("application/json")]
public sealed partial class ElectricityController(IUnitOfWork unitOfWork) : ControllerBase
{
    [HttpGet("aggregates", Name = "GetElectricityAggregates")]
    [ProducesResponseType(typeof(IReadOnlyList<ElectricityAggregateResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<ElectricityAggregateResponse>>> GetAggregatesAsync(
        [FromQuery] string? yearMonth,
        [FromQuery] string? region,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(yearMonth) && !YearMonthRegex().IsMatch(yearMonth))
        {
            ModelState.AddModelError(nameof(yearMonth), "yearMonth must use yyyy-MM format.");
            return ValidationProblem(ModelState);
        }

        var aggregates = await unitOfWork.ElectricityAggregates.GetAsync(yearMonth, region, cancellationToken);
        var response = aggregates
            .Select(x => new ElectricityAggregateResponse(
                x.YearMonth,
                x.Region,
                x.SumPPlus,
                x.SumPMinus,
                x.SourceUrl,
                x.ImportedAtUtc))
            .ToArray();

        return Ok(response);
    }

    [HttpGet("import-runs", Name = "GetElectricityImportRuns")]
    [ProducesResponseType(typeof(IReadOnlyList<ImportRunResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<ImportRunResponse>>> GetImportRunsAsync(
        [FromQuery] int? take,
        CancellationToken cancellationToken)
    {
        var pageSize = take ?? 20;
        if (pageSize is < 1 or > 100)
        {
            ModelState.AddModelError(nameof(take), "take must be between 1 and 100.");
            return ValidationProblem(ModelState);
        }

        var runs = await unitOfWork.ImportRuns.GetLatestAsync(pageSize, cancellationToken);
        var response = runs
            .Select(x => new ImportRunResponse(
                x.Id,
                x.StartedAtUtc,
                x.FinishedAtUtc,
                x.Status.ToString(),
                x.RequestedMonths,
                x.DiscoveredResources,
                x.StoredAggregateRows,
                x.DatasetUrl,
                x.ErrorMessage))
            .ToArray();

        return Ok(response);
    }

    [GeneratedRegex(@"^\d{4}-(0[1-9]|1[0-2])$")]
    private static partial Regex YearMonthRegex();
}
