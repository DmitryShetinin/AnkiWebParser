using Application.Abstractions;
using Application.Features.Study;
using Core.Models.Collection;
using Core.Models.User;
using Infrastructure.Study;
using Xunit;

namespace Study.Tests;

public sealed class StudyIsolationTests
{
    [Fact]
    public async Task Same_external_card_keeps_progress_history_and_due_queue_per_account()
    {
        var now = DateTimeOffset.UtcNow;
        var userA = Guid.NewGuid();
        var userB = Guid.NewGuid();
        var cardA = SavedCard.Create(userA, "happy-card", "happy", "adjective", "feeling pleasure", null, null, null, null, true);
        var cardB = SavedCard.Create(userB, "happy-card", "happy", "adjective", "feeling pleasure", null, null, null, null, true);
        var repository = new InMemoryStudyRepository([cardA, cardB]);
        var scheduler = new FsrsSchedulingService();
        var handler = new ReviewCardHandler(repository, scheduler);

        await handler.HandleAsync(userA, new ReviewCardCommand("happy-card", "Good"), now, default);
        await handler.HandleAsync(userB, new ReviewCardCommand("happy-card", "Again"), now, default);

        var progressA = await repository.GetProgressAsync(userA, cardA.Id, default);
        var progressB = await repository.GetProgressAsync(userB, cardB.Id, default);
        Assert.NotNull(progressA);
        Assert.NotNull(progressB);
        Assert.NotEqual(progressA.Due, progressB.Due);
        Assert.Single(repository.History, item => item.UserId == userA);
        Assert.Single(repository.History, item => item.UserId == userB);

        var dueForA = await repository.GetDueCardsAsync(userA, now.AddMinutes(2), default);
        var dueForB = await repository.GetDueCardsAsync(userB, now.AddMinutes(2), default);
        Assert.DoesNotContain(dueForA, item => item.Card.Id == cardA.Id);
        Assert.DoesNotContain(dueForA, item => item.Card.Id == cardB.Id);
        Assert.Contains(dueForB, item => item.Card.Id == cardB.Id);
        Assert.DoesNotContain(dueForB, item => item.Card.Id == cardA.Id);
    }

    [Theory]
    [InlineData("Again", 1)]
    [InlineData("Hard", 2)]
    [InlineData("Good", 3)]
    [InlineData("Easy", 4)]
    public async Task First_review_accepts_each_fsrs_rating(string rating, int expectedRating)
    {
        var now = DateTimeOffset.UtcNow;
        var userId = Guid.NewGuid();
        var card = SavedCard.Create(userId, "card", "word", "noun", "meaning", null, null, null, null, true);
        var repository = new InMemoryStudyRepository([card]);
        var handler = new ReviewCardHandler(repository, new FsrsSchedulingService());

        var result = await handler.HandleAsync(userId, new ReviewCardCommand("card", rating), now, default);

        Assert.NotNull(result);
        Assert.Single(repository.History);
        Assert.Equal(expectedRating, repository.History[0].Rating);
        Assert.NotEqual(CardState.New, result.State);
        Assert.True(result.Due > now);
    }

    [Fact]
    public async Task Cannot_review_another_accounts_card_by_changing_external_id()
    {
        var otherUserId = Guid.NewGuid();
        var otherCard = SavedCard.Create(otherUserId, "private-card", "word", "noun", "meaning", null, null, null, null, true);
        var repository = new InMemoryStudyRepository([otherCard]);
        var handler = new ReviewCardHandler(repository, new FsrsSchedulingService());

        var result = await handler.HandleAsync(Guid.NewGuid(), new ReviewCardCommand("private-card", "Good"), DateTimeOffset.UtcNow, default);

        Assert.Null(result);
        Assert.Empty(repository.History);
    }

    private sealed class InMemoryStudyRepository(IEnumerable<SavedCard> cards) : IStudyRepository
    {
        private readonly List<SavedCard> _cards = cards.ToList();
        private readonly Dictionary<(Guid UserId, Guid CardId), CardProgress> _progress = [];
        private readonly Dictionary<Guid, SchedulerSettings> _settings = [];
        public List<CardReviewHistory> History { get; } = [];

        public Task<IReadOnlyList<DueStudyCard>> GetDueCardsAsync(Guid userId, DateTimeOffset now, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<DueStudyCard>>(_cards
                .Where(card => card.UserId == userId && card.SelectedForStudy)
                .Select(card => new DueStudyCard(card, _progress.GetValueOrDefault((userId, card.Id))))
                .Where(item => item.Progress is null || item.Progress.Due <= now)
                .ToList());

        public Task<SavedCard?> GetAccessibleStudyCardAsync(Guid userId, string externalId, CancellationToken cancellationToken) =>
            Task.FromResult(_cards.FirstOrDefault(card => card.UserId == userId && card.ExternalId == externalId && card.SelectedForStudy));

        public Task<CardProgress?> GetProgressAsync(Guid userId, Guid cardId, CancellationToken cancellationToken) =>
            Task.FromResult(_progress.GetValueOrDefault((userId, cardId)));

        public Task AddProgressAsync(CardProgress progress, CancellationToken cancellationToken)
        {
            _progress.Add((progress.UserId, progress.CardId), progress);
            return Task.CompletedTask;
        }

        public Task<SchedulerSettings> GetOrCreateSchedulerSettingsAsync(Guid userId, IReadOnlyList<double> defaultParameters, CancellationToken cancellationToken)
        {
            if (!_settings.TryGetValue(userId, out var settings))
                _settings[userId] = settings = SchedulerSettings.CreateDefault(userId, defaultParameters);
            return Task.FromResult(settings);
        }

        public Task<SchedulerSettings?> GetSchedulerSettingsAsync(Guid userId, CancellationToken cancellationToken) =>
            Task.FromResult(_settings.GetValueOrDefault(userId));

        public Task SaveSchedulerSettingsAsync(SchedulerSettings settings, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task SaveReviewAsync(CardProgress progress, CardReviewHistory history, CancellationToken cancellationToken)
        {
            _progress[(progress.UserId, progress.CardId)] = progress;
            History.Add(history);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<CardReviewHistory>> GetReviewHistoryAsync(Guid userId, string externalId, int limit, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<CardReviewHistory>>(History.Where(item => item.UserId == userId).Take(limit).ToList());
    }
}
