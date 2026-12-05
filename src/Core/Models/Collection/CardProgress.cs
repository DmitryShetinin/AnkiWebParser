namespace Core.Models.Collection;

public enum CardState
{
    New = 0,
    Learning = 1,
    Review = 2,
    Relearning = 3,
}

public sealed class CardProgress
{
    private CardProgress() { }

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public Guid CardId { get; private set; }
    public CardState State { get; private set; }
    public int? Step { get; private set; }
    public double? Stability { get; private set; }
    public double? Difficulty { get; private set; }
    public DateTimeOffset Due { get; private set; }
    public DateTimeOffset? LastReview { get; private set; }
    public int Version { get; private set; }

    public Core.Models.User.User User { get; private set; } = null!;
    public SavedCard Card { get; private set; } = null!;

    public static CardProgress CreateNew(Guid userId, Guid cardId, DateTimeOffset now) => new()
    {
        Id = Guid.NewGuid(),
        UserId = userId,
        CardId = cardId,
        State = CardState.New,
        Due = now.ToUniversalTime(),
    };

    public void ApplySchedule(CardState state, int? step, double? stability, double? difficulty,
        DateTimeOffset due, DateTimeOffset lastReview)
    {
        if (stability is < 0 || difficulty is < 0)
            throw new ArgumentOutOfRangeException(nameof(stability), "FSRS memory values cannot be negative.");

        State = state;
        Step = step;
        Stability = stability;
        Difficulty = difficulty;
        Due = due.ToUniversalTime();
        LastReview = lastReview.ToUniversalTime();
        Version++;
    }
}
