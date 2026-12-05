using Application.Abstractions;

namespace Application.Features.Collection;

public sealed class SetMeaningSelectionHandler(ISavedCardRepository cards, IDeckRepository decks)
{
    public async Task<bool> HandleAsync(Guid userId, string externalId, bool selected, CancellationToken cancellationToken)
    {
        var card = await cards.GetByExternalIdAsync(userId, externalId, cancellationToken);
        if (card is null) return false;
        card.SetSelectedForStudy(selected);
        if (selected)
        {
            const string deckName = "My vocabulary";
            var deck = await decks.GetByNameAsync(userId, deckName, cancellationToken);
            if (deck is null)
            {
                deck = Core.Models.Deck.Create(userId, deckName);
                await decks.AddAsync(deck, cancellationToken);
            }
            if (!deck.Cards.Any(membership => membership.SavedCardId == card.Id))
                deck.AddCard(card);
        }
        await cards.SaveChangesAsync(cancellationToken);
        return true;
    }
}
