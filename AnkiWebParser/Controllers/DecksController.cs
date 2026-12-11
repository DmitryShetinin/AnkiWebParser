using System.Security.Claims;
using Application.Features.Collection;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AnkiWebParser.Controllers;

[ApiController]
[Authorize]
[Route("api/decks")]
public sealed class DecksController(GetDecksHandler handler, CreateDeckHandler createDeckHandler) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<DeckDto>>> Get(CancellationToken cancellationToken)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdClaim, out var userId))
            return Unauthorized();

        return Ok(await handler.HandleAsync(userId, cancellationToken));
    }

    [HttpPost]
    public async Task<ActionResult<DeckDto>> Create(
        [FromBody] CreateDeckRequest request,
        CancellationToken cancellationToken)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdClaim, out var userId))
            return Unauthorized();
        if (string.IsNullOrWhiteSpace(request.Name))
            return BadRequest(new { message = "A deck name is required." });

        var deck = await createDeckHandler.HandleAsync(userId, request.Name, request.Description, cancellationToken);
        if (deck is null)
            return Conflict(new { message = "A deck with this name already exists." });
        return Ok(deck);
    }
}

public sealed record CreateDeckRequest(
    [Required, StringLength(120, MinimumLength = 1)] string Name,
    [StringLength(500)] string? Description = null);
