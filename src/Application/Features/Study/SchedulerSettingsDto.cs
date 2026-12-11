namespace Application.Features.Study;

public sealed record SchedulerSettingsDto(
    double DesiredRetention,
    bool EnableFuzzing,
    int MaximumIntervalDays,
    IReadOnlyList<int> LearningStepsSeconds,
    IReadOnlyList<int> RelearningStepsSeconds,
    IReadOnlyList<double> Parameters);

public sealed record UpdateSchedulerSettingsCommand(
    double DesiredRetention,
    bool EnableFuzzing,
    int MaximumIntervalDays,
    IReadOnlyList<int> LearningStepsSeconds,
    IReadOnlyList<int> RelearningStepsSeconds,
    IReadOnlyList<double> Parameters);
