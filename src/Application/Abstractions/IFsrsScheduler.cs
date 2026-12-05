using Core.Models.Collection;
using Core.Models.User;

namespace Application.Abstractions;

public sealed record FsrsScheduleResult(
    CardState State,
    int? Step,
    double? Stability,
    double? Difficulty,
    DateTimeOffset Due,
    DateTimeOffset LastReview,
    double Retrievability);

public interface IFsrsScheduler
{
    IReadOnlyList<double> DefaultParameters { get; }
    void ValidateParameters(IReadOnlyList<double> parameters);
    FsrsScheduleResult Review(CardProgress progress, SchedulerSettings settings, int rating,
        DateTimeOffset reviewDate, long? reviewDurationMs);
    double GetRetrievability(CardProgress progress, SchedulerSettings settings, DateTimeOffset now);
}
