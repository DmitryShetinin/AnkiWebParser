namespace Application.Abstractions;

public interface IDictionarySettingsProvider
{
    Task<DictionarySettings> GetForCurrentRequestAsync(
        CancellationToken cancellationToken = default);
}
