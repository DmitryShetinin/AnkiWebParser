using Application.Abstractions;
using Core.Models;

namespace Application.Features.Words;

public sealed class SearchWordsHandler(
    IDictionarySettingsProvider settingsProvider,
    IWordService wordService)
{
    public async Task<IReadOnlyList<Card>> HandleAsync(
        string word,
        CancellationToken cancellationToken = default)
    {
        var settings = await settingsProvider.GetForCurrentRequestAsync(cancellationToken);
        return await wordService.GetCardsAsync(word, settings, cancellationToken);
    }
}
