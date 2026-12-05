using Application.Abstractions;
using Core.Models.Collection;

namespace Application.Features.Study;

public sealed record CardReviewHistoryDto(
    string ExternalId,
    string Word,
    int Rating,
    DateTimeOffset ReviewDate,
    long? ReviewDurationMs,
    CardState StateBefore,
    CardState StateAfter,
    double? StabilityBefore,
    double? StabilityAfter,
    double? DifficultyBefore,
    double? DifficultyAfter);

public sealed class GetReviewHistoryHandler(IStudyRepository repository)
{
    public async Task<IReadOnlyList<CardReviewHistoryDto>> HandleAsync(Guid userId, string externalId,
        int limit, CancellationToken cancellationToken)
    {
        var history = await repository.GetReviewHistoryAsync(userId, externalId, Math.Clamp(limit, 1, 200), cancellationToken);
        return history.Select(item => new CardReviewHistoryDto(item.Card.ExternalId, item.Card.Word,
            item.Rating, item.ReviewDate, item.ReviewDurationMs, item.StateBefore, item.StateAfter,
            item.StabilityBefore, item.StabilityAfter, item.DifficultyBefore, item.DifficultyAfter)).ToList();
    }
}
