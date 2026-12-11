using Application.Abstractions;
using Microsoft.Extensions.Caching.Memory;
using DictionarySettingsModel = global::DictionarySettings;

namespace Application.Features.SettingsUser.DictionarySettings;

public sealed class DictionarySettingsHandler(
    IProfileRepository profiles,
    IUnitOfWork unitOfWork,
    IMemoryCache cache)
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(15);

    public async Task<DictionarySettingsModel> GetAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (cache.TryGetValue(GetCacheKey(userId), out CachedDictionarySettings? cached) && cached is not null)
        {
            return cached.ToSettings();
        }

        var profile = await profiles.GetByUserIdAsync(userId, cancellationToken);
        var settings = profile?.Dictionary ?? new DictionarySettingsModel();
        CacheSettings(userId, settings);
        return Copy(settings);
    }

    public async Task<DictionarySettingsModel> UpdateAsync(
        Guid userId,
        DictionarySettingsModel settings,
        CancellationToken cancellationToken = default)
    {
        var profile = await profiles.GetByUserIdAsync(userId, cancellationToken);
        if (profile is null)
        {
            profile = Profile.Create(userId);
            profile.Dictionary = settings;
            await profiles.AddAsync(profile, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            CacheSettings(userId, profile.Dictionary);
            return Copy(profile.Dictionary);
        }

        profile.Dictionary = settings;
        await profiles.UpdateAsync(profile, cancellationToken);
        CacheSettings(userId, profile.Dictionary);
        return Copy(profile.Dictionary);
    }

    public void RefreshCache(Guid userId, DictionarySettingsModel settings) => CacheSettings(userId, settings);

    private void CacheSettings(Guid userId, DictionarySettingsModel settings) =>
        cache.Set(GetCacheKey(userId), CachedDictionarySettings.From(settings), CacheDuration);

    private static string GetCacheKey(Guid userId) => $"profile:dictionary-settings:{userId:D}";

    private static DictionarySettingsModel Copy(DictionarySettingsModel settings) =>
        CachedDictionarySettings.From(settings).ToSettings();

    private sealed record CachedDictionarySettings(
        int MaxSynonyms,
        int MaxAntonyms,
        int MaxRelatedWords,
        int MaxExamples)
    {
        public static CachedDictionarySettings From(DictionarySettingsModel settings) => new(
            settings.MaxSynonyms,
            settings.MaxAntonyms,
            settings.MaxRelatedWords,
            settings.MaxExamples);

        public DictionarySettingsModel ToSettings() => new()
        {
            MaxSynonyms = MaxSynonyms,
            MaxAntonyms = MaxAntonyms,
            MaxRelatedWords = MaxRelatedWords,
            MaxExamples = MaxExamples
        };
    }
}
