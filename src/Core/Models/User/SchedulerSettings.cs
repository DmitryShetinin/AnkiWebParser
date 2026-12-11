using System.Text.Json;

namespace Core.Models.User;

public sealed class SchedulerSettings
{
    private SchedulerSettings() { }

    public Guid UserId { get; private set; }
    public double DesiredRetention { get; private set; } = 0.9;
    public bool EnableFuzzing { get; private set; } = true;
    public int MaximumIntervalDays { get; private set; } = 36500;
    public string LearningStepsJson { get; private set; } = "[60,600]";
    public string RelearningStepsJson { get; private set; } = "[600]";
    public string ParametersJson { get; private set; } = "[]";
    public DateTime UpdatedAt { get; private set; } = DateTime.UtcNow;

    public User User { get; private set; } = null!;

    public static SchedulerSettings CreateDefault(Guid userId, IReadOnlyList<double> defaultParameters)
    {
        if (defaultParameters.Count != 21)
            throw new ArgumentException("FSRS-6 requires exactly 21 parameters.", nameof(defaultParameters));

        return new SchedulerSettings
        {
            UserId = userId,
            DesiredRetention = 0.9,
            EnableFuzzing = true,
            MaximumIntervalDays = 36500,
            LearningStepsJson = JsonSerializer.Serialize(new[] { 60, 600 }),
            RelearningStepsJson = JsonSerializer.Serialize(new[] { 600 }),
            ParametersJson = JsonSerializer.Serialize(defaultParameters),
            UpdatedAt = DateTime.UtcNow,
        };
    }

    public void Update(double desiredRetention, bool enableFuzzing, int maximumIntervalDays,
        IReadOnlyList<int> learningStepsSeconds, IReadOnlyList<int> relearningStepsSeconds,
        IReadOnlyList<double> parameters)
    {
        if (desiredRetention is < 0.01 or > 0.999)
            throw new ArgumentOutOfRangeException(nameof(desiredRetention), "Desired retention must be between 0.01 and 0.999.");
        if (maximumIntervalDays < 1)
            throw new ArgumentOutOfRangeException(nameof(maximumIntervalDays));
        if (learningStepsSeconds.Any(step => step <= 0) || relearningStepsSeconds.Any(step => step <= 0))
            throw new ArgumentException("Scheduler steps must be positive seconds.");
        if (parameters.Count != 21)
            throw new ArgumentException("FSRS-6 requires exactly 21 parameters.", nameof(parameters));

        DesiredRetention = desiredRetention;
        EnableFuzzing = enableFuzzing;
        MaximumIntervalDays = maximumIntervalDays;
        LearningStepsJson = JsonSerializer.Serialize(learningStepsSeconds);
        RelearningStepsJson = JsonSerializer.Serialize(relearningStepsSeconds);
        ParametersJson = JsonSerializer.Serialize(parameters);
        UpdatedAt = DateTime.UtcNow;
    }
}
