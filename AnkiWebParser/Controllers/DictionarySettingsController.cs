using Application.Abstractions;
using Application.Features.SettingsUser.DictionarySettings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using DictionarySettingsModel = global::DictionarySettings;

namespace AnkiWebParser.Controllers;

[ApiController]
[Authorize]
[Route("api/profile/dictionary-settings")]
public sealed class DictionarySettingsController(
    DictionarySettingsHandler handler,
    IDictionarySettingsProvider settingsProvider,
    ICurrentUserService currentUser) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<DictionarySettingsRequest>> Get(CancellationToken cancellationToken)
    {
        try
        {
            var settings = await settingsProvider.GetForCurrentRequestAsync(cancellationToken);
            return Ok(ToRequest(settings));
        }
        catch (UnauthorizedAccessException)
        {
            return Unauthorized();
        }
    }

    [HttpPut]
    public async Task<ActionResult<DictionarySettingsRequest>> Update(
        [FromBody] DictionarySettingsRequest request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is not Guid userId)
        {
            return Unauthorized();
        }

        var settings = new DictionarySettingsModel
        {
            MaxSynonyms = Math.Clamp(request.MaxSynonyms, 0, 50),
            MaxAntonyms = Math.Clamp(request.MaxAntonyms, 0, 50),
            MaxRelatedWords = Math.Clamp(request.MaxRelatedWords, 0, 50),
            MaxExamples = Math.Clamp(request.MaxExamples, 0, 20)
        };

        var savedSettings = await handler.UpdateAsync(userId, settings, cancellationToken);
        return Ok(ToRequest(savedSettings));
    }

    private static DictionarySettingsRequest ToRequest(DictionarySettingsModel settings) => new(
        settings.MaxSynonyms,
        settings.MaxAntonyms,
        settings.MaxRelatedWords,
        settings.MaxExamples);
}
