using Core.Models.Collection;

namespace Core.Models.User;

// Local identity row retained only for Anki-owned foreign keys. Credentials and
// authentication data are owned by AuthenticationService.
public sealed class User
{
    public Guid Id { get; private set; }
    public Profile Profile { get; private set; } = null!;
    public ICollection<SavedCard> SavedCards { get; private set; } = new List<SavedCard>();
    public ICollection<Deck> Decks { get; private set; } = new List<Deck>();
    public ICollection<CardProgress> CardProgresses { get; private set; } = new List<CardProgress>();
    public ICollection<CardReviewHistory> CardReviewHistory { get; private set; } = new List<CardReviewHistory>();
    public SchedulerSettings? SchedulerSettings { get; private set; }

    private User() { }

    public static User CreateIdentity(Guid id)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("User ID cannot be empty", nameof(id));

        var user = new User { Id = id };
        user.Profile = Profile.Create(id);
        user.Profile.User = user;
        return user;
    }
}
