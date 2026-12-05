using Core.Models.Collection;
using Core.Models.User;

namespace Application.Abstractions;

public sealed record DueStudyCard(SavedCard Card, CardProgress? Progress);

public interface IStudyRepository
{
    Task<IReadOnlyList<DueStudyCard>> GetDueCardsAsync(Guid userId, DateTimeOffset now, CancellationToken cancellationToken);
    Task<SavedCard?> GetAccessibleStudyCardAsync(Guid userId, string externalId, CancellationToken cancellationToken);
    Task<CardProgress?> GetProgressAsync(Guid userId, Guid cardId, CancellationToken cancellationToken);
    Task AddProgressAsync(CardProgress progress, CancellationToken cancellationToken);
    Task<SchedulerSettings> GetOrCreateSchedulerSettingsAsync(Guid userId, IReadOnlyList<double> defaultParameters, CancellationToken cancellationToken);
    Task<SchedulerSettings?> GetSchedulerSettingsAsync(Guid userId, CancellationToken cancellationToken);
    Task SaveSchedulerSettingsAsync(SchedulerSettings settings, CancellationToken cancellationToken);
    Task SaveReviewAsync(CardProgress progress, CardReviewHistory history, CancellationToken cancellationToken);
    Task<IReadOnlyList<CardReviewHistory>> GetReviewHistoryAsync(Guid userId, string externalId, int limit, CancellationToken cancellationToken);
}
