using Application.Abstractions;
using Core.Models;

namespace Application.Features.Collection;

public sealed class CreateDeckHandler(IDeckRepository decks, IUnitOfWork unitOfWork)
{
    public async Task<DeckDto?> HandleAsync(
        Guid userId,
        string name,
        string? description,
        CancellationToken cancellationToken)
    {
        var normalizedName = name.Trim();
        var existingDecks = await decks.GetByUserIdAsync(userId, cancellationToken);
        if (existingDecks.Any(deck => string.Equals(deck.Name, normalizedName, StringComparison.OrdinalIgnoreCase)))
            return null;

        var deck = Deck.Create(userId, normalizedName, description);
        await decks.AddAsync(deck, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new DeckDto(deck.Id, deck.Name, deck.Description, []);
    }
}
