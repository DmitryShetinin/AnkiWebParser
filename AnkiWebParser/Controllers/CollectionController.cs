using System.Security.Claims;
using Application.Features.Collection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AnkiWebParser.Controllers;

[ApiController]
[Authorize]
[Route("api/collection")]
public sealed class CollectionController : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CollectionCardDto>>> Get(
        [FromServices] GetCollectionHandler handler,
        CancellationToken cancellationToken) =>
        Ok(await handler.HandleAsync(GetUserId(), cancellationToken));

    [HttpPost("import")]
    public async Task<ActionResult<object>> Import(
        [FromBody] IReadOnlyList<CollectionCardDto> cards,
        [FromServices] ImportCollectionHandler handler,
        [FromQuery] Guid? deckId,
        CancellationToken cancellationToken)
    {
        try
        {
            var importedCount = await handler.HandleAsync(GetUserId(), cards, cancellationToken, deckId);
            return Ok(new { importedCount });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { message = "The selected deck does not exist." });
        }
    }

    [HttpPut("library/{externalId}/selection")]
    public async Task<IActionResult> SetMeaningSelection(
        string externalId,
        [FromBody] SetMeaningSelectionRequest request,
        [FromServices] SetMeaningSelectionHandler handler,
        CancellationToken cancellationToken)
    {
        try
        {
            var updated = await handler.HandleAsync(GetUserId(), externalId, request.Selected, cancellationToken, request.DeckId);
            return updated ? NoContent() : NotFound();
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { message = "The selected deck does not exist." });
        }
    }

    private Guid GetUserId()
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(userIdClaim, out var userId) ? userId : throw new UnauthorizedAccessException();
    }
}

public sealed record SetMeaningSelectionRequest(bool Selected, Guid? DeckId = null);
