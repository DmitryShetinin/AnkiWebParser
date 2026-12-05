using Core.Models;
using Core.Models.Collection;

namespace Core.Models.User;

public sealed class User
{
    public Guid Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public Profile Profile { get; private set; } = null!;
    public ICollection<SavedCard> SavedCards { get; private set; } = new List<SavedCard>();
    public ICollection<Deck> Decks { get; private set; } = new List<Deck>();
    public ICollection<CardProgress> CardProgresses { get; private set; } = new List<CardProgress>();
    public ICollection<CardReviewHistory> CardReviewHistory { get; private set; } = new List<CardReviewHistory>();
    public SchedulerSettings? SchedulerSettings { get; private set; }

    private User()
    {
    }

    public static User Create(
        string username,
        string email,
        string passwordHash)
    {
        var user = new User
        {
            Id = Guid.NewGuid(),
            Username = username,
            Email = email,
            PasswordHash = passwordHash,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        user.Profile = Profile.Create(user.Id);

        return user;
    }
}
