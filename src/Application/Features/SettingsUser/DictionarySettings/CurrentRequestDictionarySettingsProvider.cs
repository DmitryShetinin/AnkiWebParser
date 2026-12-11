using Application.Abstractions;
using DictionarySettingsModel = global::DictionarySettings;
namespace Application.Features.SettingsUser.DictionarySettings;

public sealed class CurrentRequestDictionarySettingsProvider(
    ICurrentUserService currentUser,
    DictionarySettingsHandler settingsHandler) : IDictionarySettingsProvider
{
    public Task<DictionarySettingsModel> GetForCurrentRequestAsync(
        CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsAuthenticated)
        {
            return Task.FromResult(new DictionarySettingsModel());
        }

        if (currentUser.UserId is null)
        {
            throw new UnauthorizedAccessException("The authenticated request has no valid user ID.");
        }

        return settingsHandler.GetAsync(currentUser.UserId.Value, cancellationToken);
    }
}
