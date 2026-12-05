using System.Security.Claims;
using Application.Features.Study;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AnkiWebParser.Controllers;

[ApiController]
[Authorize]
[Route("api/study")]
public sealed class StudyController : ControllerBase
{
    [HttpGet("due")]
    public async Task<ActionResult<IReadOnlyList<StudyCardDto>>> GetDue(
        [FromServices] GetDueCardsHandler handler,
        CancellationToken cancellationToken) =>
        Ok(await handler.HandleAsync(GetUserId(), DateTimeOffset.UtcNow, cancellationToken));

    [HttpPost("reviews")]
    public async Task<ActionResult<ReviewCardResult>> Review(
        [FromBody] ReviewCardCommand command,
        [FromServices] ReviewCardHandler handler,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await handler.HandleAsync(GetUserId(), command, DateTimeOffset.UtcNow, cancellationToken);
            return result is null ? NotFound() : Ok(result);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new ProblemDetails { Title = "Invalid review", Detail = exception.Message, Status = 400 });
        }
    }

    [HttpGet("settings")]
    public async Task<ActionResult<SchedulerSettingsDto>> GetSettings(
        [FromServices] SchedulerSettingsHandler handler,
        CancellationToken cancellationToken) =>
        Ok(await handler.GetAsync(GetUserId(), cancellationToken));

    [HttpPut("settings")]
    public async Task<ActionResult<SchedulerSettingsDto>> UpdateSettings(
        [FromBody] UpdateSchedulerSettingsCommand command,
        [FromServices] SchedulerSettingsHandler handler,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await handler.UpdateAsync(GetUserId(), command, cancellationToken));
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new ProblemDetails { Title = "Invalid scheduler settings", Detail = exception.Message, Status = 400 });
        }
    }

    [HttpGet("history/{externalId}")]
    public async Task<ActionResult<IReadOnlyList<CardReviewHistoryDto>>> GetHistory(
        string externalId,
        [FromServices] GetReviewHistoryHandler handler,
        [FromQuery] int limit = 100,
        CancellationToken cancellationToken = default) =>
        Ok(await handler.HandleAsync(GetUserId(), externalId, limit, cancellationToken));

    private Guid GetUserId()
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(claim, out var userId) ? userId : throw new UnauthorizedAccessException();
    }
}
