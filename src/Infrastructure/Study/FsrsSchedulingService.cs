using System.Text.Json;
using Application.Abstractions;
using Core.Models.Collection;
using Core.Models.User;
using FsrsSharp.Configuration;
using FsrsSharp.Core;
using FsrsSharp.Models;

namespace Infrastructure.Study;

public sealed class FsrsSchedulingService : IFsrsScheduler
{
    public IReadOnlyList<double> DefaultParameters { get; } = new FsrsParameters().Weights.ToArray();

    public void ValidateParameters(IReadOnlyList<double> parameters) => _ = new FsrsParameters(weights: parameters.ToArray());

    public FsrsScheduleResult Review(CardProgress progress, SchedulerSettings settings, int rating,
        DateTimeOffset reviewDate, long? reviewDurationMs)
    {
        var scheduler = new Scheduler(ToConfig(settings));
        var result = scheduler.ReviewCard(ToFsrsCard(progress), ToFsrsRating(rating),
            reviewDate.ToUniversalTime(), reviewDurationMs);
        var card = result.Card;
        return new FsrsScheduleResult(ToDomainState(card.State), card.Step, card.Stability, card.Difficulty,
            card.Due, card.LastReview ?? reviewDate.ToUniversalTime(), scheduler.GetCardRetrievability(card, reviewDate));
    }

    public double GetRetrievability(CardProgress progress, SchedulerSettings settings, DateTimeOffset now) =>
        new Scheduler(ToConfig(settings)).GetCardRetrievability(ToFsrsCard(progress), now.ToUniversalTime());

    private static FsrsConfig ToConfig(SchedulerSettings settings)
    {
        var learningSeconds = JsonSerializer.Deserialize<int[]>(settings.LearningStepsJson) ?? [];
        var relearningSeconds = JsonSerializer.Deserialize<int[]>(settings.RelearningStepsJson) ?? [];
        var weights = JsonSerializer.Deserialize<double[]>(settings.ParametersJson) ?? [];
        return new FsrsConfig
        {
            DesiredRetention = settings.DesiredRetention,
            EnableFuzzing = settings.EnableFuzzing,
            MaximumInterval = settings.MaximumIntervalDays,
            LearningSteps = learningSeconds.Select(seconds => TimeSpan.FromSeconds(seconds)).ToArray(),
            RelearningSteps = relearningSeconds.Select(seconds => TimeSpan.FromSeconds(seconds)).ToArray(),
            Parameters = new FsrsParameters(weights: weights),
        };
    }

    private static Card ToFsrsCard(CardProgress progress) => new(
        cardId: progress.CardId,
        state: ToFsrsState(progress.State),
        step: progress.Step,
        stability: progress.Stability,
        difficulty: progress.Difficulty,
        due: progress.Due,
        lastReview: progress.LastReview);

    private static FsrsSharp.Models.State ToFsrsState(CardState state) => state switch
    {
        CardState.New => FsrsSharp.Models.State.New,
        CardState.Learning => FsrsSharp.Models.State.Learning,
        CardState.Review => FsrsSharp.Models.State.Review,
        CardState.Relearning => FsrsSharp.Models.State.Relearning,
        _ => throw new ArgumentOutOfRangeException(nameof(state)),
    };

    private static CardState ToDomainState(FsrsSharp.Models.State state) => state switch
    {
        FsrsSharp.Models.State.New => CardState.New,
        FsrsSharp.Models.State.Learning => CardState.Learning,
        FsrsSharp.Models.State.Review => CardState.Review,
        FsrsSharp.Models.State.Relearning => CardState.Relearning,
        _ => throw new ArgumentOutOfRangeException(nameof(state)),
    };

    private static Rating ToFsrsRating(int rating) => rating switch
    {
        1 => Rating.Again,
        2 => Rating.Hard,
        3 => Rating.Good,
        4 => Rating.Easy,
        _ => throw new ArgumentOutOfRangeException(nameof(rating), "Rating must be 1 through 4."),
    };
}
