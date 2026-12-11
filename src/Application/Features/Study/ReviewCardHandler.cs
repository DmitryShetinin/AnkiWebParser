using Application.Abstractions;
using Core.Models.Collection;

namespace Application.Features.Study;

public sealed record ReviewCardCommand(string ExternalId, string Rating, long? ReviewDurationMs = null);
public sealed record ReviewCardResult(DateTimeOffset Due, CardState State, double Stability, double Difficulty, double Retrievability);

public sealed class ReviewCardHandler(IStudyRepository repository, IFsrsScheduler scheduler)
{
    public async Task<ReviewCardResult?> HandleAsync(Guid userId, ReviewCardCommand command,
        DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.ExternalId))
            throw new ArgumentException("ExternalId is required.", nameof(command));
        if (command.ReviewDurationMs is < 0)
            throw new ArgumentOutOfRangeException(nameof(command), "Review duration cannot be negative.");
        if (!TryParseRating(command.Rating, out var rating))
            throw new ArgumentException("Rating must be Again, Hard, Good, or Easy.", nameof(command));

        var card = await repository.GetAccessibleStudyCardAsync(userId, command.ExternalId, cancellationToken);
        if (card is null) return null;

        var settings = await repository.GetOrCreateSchedulerSettingsAsync(userId, scheduler.DefaultParameters, cancellationToken);
        var progress = await repository.GetProgressAsync(userId, card.Id, cancellationToken);
        if (progress is null)
        {
            progress = CardProgress.CreateNew(userId, card.Id, now);
            await repository.AddProgressAsync(progress, cancellationToken);
        }

        var stateBefore = progress.State;
        var stabilityBefore = progress.Stability;
        var difficultyBefore = progress.Difficulty;
        var schedule = scheduler.Review(progress, settings, (int)rating, now, command.ReviewDurationMs);
        progress.ApplySchedule(schedule.State, schedule.Step, schedule.Stability, schedule.Difficulty,
            schedule.Due, schedule.LastReview);

        var history = CardReviewHistory.Create(userId, card.Id, (int)rating, now, command.ReviewDurationMs,
            stateBefore, schedule.State, stabilityBefore, schedule.Stability, difficultyBefore, schedule.Difficulty);
        await repository.SaveReviewAsync(progress, history, cancellationToken);

        return new ReviewCardResult(schedule.Due, schedule.State, schedule.Stability!.Value,
            schedule.Difficulty!.Value, schedule.Retrievability);
    }

    private static bool TryParseRating(string? value, out StudyRating rating) =>
        Enum.TryParse(value, ignoreCase: true, out rating) && Enum.IsDefined(rating);
}

public enum StudyRating
{
    Again = 1,
    Hard = 2,
    Good = 3,
    Easy = 4,
}
