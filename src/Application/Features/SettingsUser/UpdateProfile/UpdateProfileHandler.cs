

using Application.Abstractions;
using Application.Features.SettingsUser.DictionarySettings;

public sealed class UpdateProfileHandler
{
    private readonly IProfileRepository _repository;
    private readonly DictionarySettingsHandler _dictionarySettings;

    public UpdateProfileHandler(
        IProfileRepository repository,
        DictionarySettingsHandler dictionarySettings)
    {
        _repository = repository;
        _dictionarySettings = dictionarySettings;
    }

   public async Task<Profile> Handle(
    Guid profileId,
    UpdateProfileCommand command,
    CancellationToken cancellationToken = default)
{
    var profile = await _repository.GetByIdAsync(
        profileId,
        cancellationToken);

    if (profile is null)
    {
        profile = Profile.Create(profileId);
      
        ApplySettings(profile, command);

        await _repository.AddAsync(
            profile,
            cancellationToken);
    }
    else
    {
        ApplySettings(profile, command);
    }

     await _repository.UpdateAsync(
            profile,
            cancellationToken);

    _dictionarySettings.RefreshCache(profile.UserId, profile.Dictionary);

    return profile;
}

    private static void ApplySettings(
    Profile profile,
    UpdateProfileCommand command)
    {
       
        profile.Account.Avatar = command.Avatar;

        profile.Dictionary.MaxSynonyms = command.MaxSynonyms;
        profile.Dictionary.MaxAntonyms = command.MaxAntonyms;
        profile.Dictionary.MaxRelatedWords = command.MaxRelatedWords;
        profile.Dictionary.MaxExamples = command.MaxExamples;
 

        profile.Appearance.CardStyle = command.CardStyle;
        profile.Appearance.Theme = command.Theme;
    }
}
