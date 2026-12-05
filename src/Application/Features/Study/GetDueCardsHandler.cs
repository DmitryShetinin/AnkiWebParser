using Application.Abstractions;
using Core.Models.Collection;

namespace Application.Features.Study;

public sealed class GetDueCardsHandler(IStudyRepository repository, IFsrsScheduler scheduler)
{
    public async Task<IReadOnlyList<StudyCardDto>> HandleAsync(Guid userId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var settings = await repository.GetOrCreateSchedulerSettingsAsync(userId, scheduler.DefaultParameters, cancellationToken);
        var dueCards = await repository.GetDueCardsAsync(userId, now, cancellationToken);
        return dueCards.Select(item => ToDto(item, settings, scheduler, now)).ToList();
    }

    private static StudyCardDto ToDto(DueStudyCard item, Core.Models.User.SchedulerSettings settings,
        IFsrsScheduler scheduler, DateTimeOffset now)
    {
        var progress = item.Progress;
        var retrievability = progress is null ? 0 : scheduler.GetRetrievability(progress, settings, now);
        return new StudyCardDto(item.Card.ExternalId, item.Card.Word, item.Card.PartOfSpeech, item.Card.Definition,
            item.Card.Examples, item.Card.Synonyms, item.Card.Antonyms, item.Card.RelatedWords,
            progress?.State ?? CardState.New, progress?.Step, progress?.Stability, progress?.Difficulty,
            progress?.Due ?? now, progress?.LastReview, retrievability);
    }
}
