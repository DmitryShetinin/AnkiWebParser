namespace Core.Models.Collection;

public sealed class CardReviewHistory
{
    private CardReviewHistory() { }

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public Guid CardId { get; private set; }
    public int Rating { get; private set; }
    public DateTimeOffset ReviewDate { get; private set; }
    public long? ReviewDurationMs { get; private set; }
    public double? StabilityBefore { get; private set; }
    public double? StabilityAfter { get; private set; }
    public double? DifficultyBefore { get; private set; }
    public double? DifficultyAfter { get; private set; }
    public CardState StateBefore { get; private set; }
    public CardState StateAfter { get; private set; }

    public Core.Models.User.User User { get; private set; } = null!;
    public SavedCard Card { get; private set; } = null!;

    public static CardReviewHistory Create(Guid userId, Guid cardId, int rating, DateTimeOffset reviewDate,
        long? reviewDurationMs, CardState stateBefore, CardState stateAfter,
        double? stabilityBefore, double? stabilityAfter, double? difficultyBefore, double? difficultyAfter) => new()
    {
        Id = Guid.NewGuid(),
        UserId = userId,
        CardId = cardId,
        Rating = rating,
        ReviewDate = reviewDate.ToUniversalTime(),
        ReviewDurationMs = reviewDurationMs,
        StateBefore = stateBefore,
        StateAfter = stateAfter,
        StabilityBefore = stabilityBefore,
        StabilityAfter = stabilityAfter,
        DifficultyBefore = difficultyBefore,
        DifficultyAfter = difficultyAfter,
    };
}
