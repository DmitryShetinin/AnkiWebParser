using Microsoft.Extensions.Caching.Memory;
using Application.Dictionary.Merriam;
using Application.Abstractions;
using Application.Merriam;
using Core.Extensions;
using Core.Models;

public sealed class WordService(
    IMerriamDictionaryClient dictionaryClient,
    IDictionaryParser dictionaryParser,
    IMemoryCache cache) : IWordService
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromHours(24);

    public async Task<IReadOnlyList<Card>> GetCardsAsync(
        string word,
        DictionarySettings settings,
        CancellationToken cancellationToken)
    {
        var dictionaryData = await GetDictionaryDataAsync(word, cancellationToken);
        var wordEntry = dictionaryParser.Parse(dictionaryData);
        return ApplySettings(wordEntry.ToCards(), settings);
    }

    private static IReadOnlyList<Card> ApplySettings(
        IReadOnlyList<Card> cards,
        DictionarySettings settings) => cards
        .Select(card => new Card
        {
            UserId = card.UserId,
            Word = card.Word,
            PartOfSpeech = card.PartOfSpeech,
            Definition = card.Definition,
            ExternalId = card.ExternalId,
            Synonyms = card.Synonyms.Take(Math.Max(0, settings.MaxSynonyms)).ToArray(),
            Antonyms = card.Antonyms.Take(Math.Max(0, settings.MaxAntonyms)).ToArray(),
            RelatedWords = card.RelatedWords.Take(Math.Max(0, settings.MaxRelatedWords)).ToArray(),
            Examples = card.Examples.Take(Math.Max(0, settings.MaxExamples)).ToArray()
        })
        .ToArray();

    private async Task<IReadOnlyList<MerriamEntryDto>> GetDictionaryDataAsync(
        string word,
        CancellationToken cancellationToken)
    {
        var normalizedWord = word.Trim().ToLowerInvariant();
        var cacheKey = $"dictionary:int_thes:{normalizedWord}";

        if (cache.TryGetValue(cacheKey, out IReadOnlyList<MerriamEntryDto>? cachedData) && cachedData is not null)
        {
            return cachedData;
        }

        var response = await dictionaryClient.GetAsync(normalizedWord, cancellationToken);

       
        if (response.Count > 0)
        {
            cache.Set(cacheKey, response, CacheDuration);
        }

        return response;
    }
}
