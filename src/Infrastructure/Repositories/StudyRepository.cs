using System.Data;
using Application.Abstractions;
using Core.Models.Collection;
using Core.Models.User;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public sealed class StudyRepository(AppDbContext dbContext) : IStudyRepository
{
    public async Task<IReadOnlyList<DueStudyCard>> GetDueCardsAsync(Guid userId, DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var cards = await dbContext.SavedCards.AsNoTracking()
            .Where(card => card.UserId == userId && card.SelectedForStudy)
            .OrderBy(card => card.CreatedAt)
            .ToListAsync(cancellationToken);
        if (cards.Count == 0) return [];

        var ids = cards.Select(card => card.Id).ToArray();
        var progressByCard = await dbContext.CardProgresses.AsNoTracking()
            .Where(progress => progress.UserId == userId && ids.Contains(progress.CardId))
            .ToDictionaryAsync(progress => progress.CardId, cancellationToken);

        return cards
            .Where(card => !progressByCard.TryGetValue(card.Id, out var progress) || progress.Due <= now)
            .Select(card => new DueStudyCard(card,
                progressByCard.TryGetValue(card.Id, out var progress) ? progress : null))
            .ToList();
    }

    public Task<SavedCard?> GetAccessibleStudyCardAsync(Guid userId, string externalId,
        CancellationToken cancellationToken) => dbContext.SavedCards
        .FirstOrDefaultAsync(card => card.UserId == userId && card.ExternalId == externalId && card.SelectedForStudy,
            cancellationToken);

    public Task<CardProgress?> GetProgressAsync(Guid userId, Guid cardId, CancellationToken cancellationToken) =>
        dbContext.CardProgresses.FirstOrDefaultAsync(progress => progress.UserId == userId && progress.CardId == cardId,
            cancellationToken);

    public Task AddProgressAsync(CardProgress progress, CancellationToken cancellationToken) =>
        dbContext.CardProgresses.AddAsync(progress, cancellationToken).AsTask();

    public async Task<SchedulerSettings> GetOrCreateSchedulerSettingsAsync(Guid userId,
        IReadOnlyList<double> defaultParameters, CancellationToken cancellationToken)
    {
        var settings = await dbContext.SchedulerSettings.FirstOrDefaultAsync(item => item.UserId == userId, cancellationToken);
        if (settings is not null) return settings;

        settings = SchedulerSettings.CreateDefault(userId, defaultParameters);
        await dbContext.SchedulerSettings.AddAsync(settings, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        return settings;
    }

    public Task<SchedulerSettings?> GetSchedulerSettingsAsync(Guid userId, CancellationToken cancellationToken) =>
        dbContext.SchedulerSettings.FirstOrDefaultAsync(item => item.UserId == userId, cancellationToken);

    public Task SaveSchedulerSettingsAsync(SchedulerSettings settings, CancellationToken cancellationToken) =>
        dbContext.SaveChangesAsync(cancellationToken);

    public async Task SaveReviewAsync(CardProgress progress, CardReviewHistory history,
        CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        await dbContext.CardReviewHistory.AddAsync(history, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<CardReviewHistory>> GetReviewHistoryAsync(Guid userId, string externalId,
        int limit, CancellationToken cancellationToken) => await dbContext.CardReviewHistory.AsNoTracking()
        .Include(review => review.Card)
        .Where(review => review.UserId == userId && review.Card.ExternalId == externalId)
        .OrderByDescending(review => review.ReviewDate)
        .Take(limit)
        .ToListAsync(cancellationToken);
}
