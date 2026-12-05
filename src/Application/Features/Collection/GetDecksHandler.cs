using Application.Abstractions;

namespace Application.Features.Collection;

public sealed class GetDecksHandler(IDeckRepository repository, ISavedCardRepository savedCards)
{
    public async Task<IReadOnlyList<DeckDto>> HandleAsync(Guid userId, CancellationToken cancellationToken)
    {
        var decks = await repository.GetByUserIdAsync(userId, cancellationToken);
        var library = await savedCards.GetByUserIdAsync(userId, cancellationToken);
        return decks.Select(deck => new DeckDto(
            deck.Id,
            deck.Name,
            deck.Description,
            library.Where(card => deck.Cards.Any(membership =>
                    string.Equals(membership.SavedCard.Word, card.Word, StringComparison.OrdinalIgnoreCase)))
                .Select(card => new DeckCardDto(
                    card.ExternalId,
                    card.ExternalId,
                    card.Word,
                    card.PartOfSpeech,
                    card.Definition,
                    card.Examples,
                    card.Synonyms,
                    card.Antonyms,
                    card.RelatedWords,
                    card.CreatedAt,
                    card.SelectedForStudy))
                .OrderBy(card => card.AddedAt)
                .ToList())).ToList();
    }
}
