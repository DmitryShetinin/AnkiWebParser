using System.Text.Json;
using Application.Abstractions;
using Core.Models.User;

namespace Application.Features.Study;

public sealed class SchedulerSettingsHandler(IStudyRepository repository, IFsrsScheduler scheduler)
{
    public async Task<SchedulerSettingsDto> GetAsync(Guid userId, CancellationToken cancellationToken)
    {
        var settings = await repository.GetOrCreateSchedulerSettingsAsync(userId, scheduler.DefaultParameters, cancellationToken);
        return ToDto(settings);
    }

    public async Task<SchedulerSettingsDto> UpdateAsync(Guid userId, UpdateSchedulerSettingsCommand command,
        CancellationToken cancellationToken)
    {
        scheduler.ValidateParameters(command.Parameters);
        var settings = await repository.GetOrCreateSchedulerSettingsAsync(userId, scheduler.DefaultParameters, cancellationToken);
        settings.Update(command.DesiredRetention, command.EnableFuzzing, command.MaximumIntervalDays,
            command.LearningStepsSeconds, command.RelearningStepsSeconds, command.Parameters);
        await repository.SaveSchedulerSettingsAsync(settings, cancellationToken);
        return ToDto(settings);
    }

    private static SchedulerSettingsDto ToDto(SchedulerSettings settings) => new(
        settings.DesiredRetention,
        settings.EnableFuzzing,
        settings.MaximumIntervalDays,
        JsonSerializer.Deserialize<int[]>(settings.LearningStepsJson) ?? [],
        JsonSerializer.Deserialize<int[]>(settings.RelearningStepsJson) ?? [],
        JsonSerializer.Deserialize<double[]>(settings.ParametersJson) ?? []);
}
