using Application.Abstractions;
using Core.Models.Collection;
using Core.Models;

namespace Application.Features.Collection;

public sealed class ImportCollectionHandler(
    ISavedCardRepository repository,
    IDeckRepository deckRepository,
    IUnitOfWork unitOfWork)
{
    public async Task<int> HandleAsync(Guid userId, IReadOnlyList<CollectionCardDto> cards, CancellationToken cancellationToken, Guid? deckId = null)
    {
        var uniqueCards = cards.Where(card => !string.IsNullOrWhiteSpace(card.ExternalId) && !string.IsNullOrWhiteSpace(card.Word))
            .GroupBy(card => card.ExternalId).Select(group => group.First()).ToList();
        var existingCards = await repository.GetByUserIdAsync(userId, cancellationToken);
        var existingByExternalId = existingCards.ToDictionary(card => card.ExternalId, StringComparer.Ordinal);
        var existingIds = existingByExternalId.Keys.ToHashSet(StringComparer.Ordinal);
        var cardsToAdd = uniqueCards.Where(card => !existingIds.Contains(card.ExternalId))
            .Select((card, index) => SavedCard.Create(userId, card.ExternalId, card.Word, card.PartOfSpeech, card.Definition,
                card.Examples, card.Synonyms, card.Antonyms, card.RelatedWords,
                uniqueCards.Take(index).All(previous => !string.Equals(previous.Word, card.Word, StringComparison.OrdinalIgnoreCase))))
            .ToList();

        var cardsForDeck = uniqueCards
            .Where(card => existingByExternalId.ContainsKey(card.ExternalId))
            .Select(card => existingByExternalId[card.ExternalId])
            .Concat(cardsToAdd)
            .ToList();
        if (cardsForDeck.Count == 0) return 0;

        const string defaultDeckName = "My vocabulary";
        var deck = deckId is Guid selectedDeckId
            ? await deckRepository.GetByIdAsync(userId, selectedDeckId, cancellationToken)
            : await deckRepository.GetByNameAsync(userId, defaultDeckName, cancellationToken);
        if (deckId is not null && deck is null)
            throw new KeyNotFoundException("The selected deck does not exist.");
        if (deck is null)
        {
            deck = Deck.Create(userId, defaultDeckName);
            await deckRepository.AddAsync(deck, cancellationToken);
        }

        foreach (var card in cardsForDeck)
        {
            if (!deck.Cards.Any(membership => membership.SavedCardId == card.Id))
                deck.AddCard(card);
        }

        if (cardsToAdd.Count > 0)
            await repository.AddRangeAsync(cardsToAdd, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return cardsToAdd.Count;
    }
}
