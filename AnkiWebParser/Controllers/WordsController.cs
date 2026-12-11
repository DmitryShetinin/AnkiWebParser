using Application.Features.Words;
using Core.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/words")]
public sealed class WordsController : ControllerBase
{
    private readonly SearchWordsHandler _searchWordsHandler;

    public WordsController(SearchWordsHandler searchWordsHandler)
    {
        _searchWordsHandler = searchWordsHandler;
    }

    [AllowAnonymous]
    [HttpPost]
    public async Task<ActionResult<IReadOnlyList<Card>>> Search(
        [FromQuery] string word,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(word))
        {
            return BadRequest("Word is required.");
        }

        try
        {
            var cards = await _searchWordsHandler.HandleAsync(word, cancellationToken);
            return Ok(cards);
        }
        catch (UnauthorizedAccessException)
        {
            return Unauthorized();
        }
    }
}
