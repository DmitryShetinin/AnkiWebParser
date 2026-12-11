using System.Security.Claims;
using AnkiWebParser.Controllers;
using AnkiWebParser.Services;
using Application.Abstractions;
using Application.Features.SettingsUser.DictionarySettings;
using Application.Features.Words;
using Core.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Primitives;
using Xunit;
using DictionarySettingsModel = global::DictionarySettings;

namespace Study.Tests;

public sealed class DictionarySettingsSearchTests
{
    [Fact]
    public void Controller_only_validates_and_delegates_to_the_search_handler()
    {
        var action = typeof(WordsController).GetMethod(nameof(WordsController.Search));
        Assert.NotNull(action);
        Assert.Equal(
            new[] { typeof(string), typeof(CancellationToken) },
            action!.GetParameters().Select(parameter => parameter.ParameterType));
        Assert.Equal(
            new[] { typeof(SearchWordsHandler) },
            typeof(WordsController).GetConstructors().Single().GetParameters().Select(parameter => parameter.ParameterType));
        Assert.Equal(
            new[] { typeof(IDictionarySettingsProvider), typeof(IWordService) },
            typeof(SearchWordsHandler).GetConstructors().Single().GetParameters().Select(parameter => parameter.ParameterType));
    }

    [Fact]
    public async Task Authenticated_users_receive_settings_from_their_own_profiles()
    {
        var userA = Guid.NewGuid();
        var userB = Guid.NewGuid();
        var wordService = new CapturingWordService();
        var userASettings = new DictionarySettingsModel { MaxSynonyms = 1, MaxExamples = 0 };
        var userBSettings = new DictionarySettingsModel { MaxSynonyms = 9, MaxExamples = 4 };
        var profiles = new InMemoryProfileRepository(
        [
            CreateProfile(userA, userASettings),
            CreateProfile(userB, userBSettings)
        ]);
        var settingsHandler = CreateSettingsHandler(profiles);

        var resultA = await CreateController(new FakeCurrentUserService(true, userA), settingsHandler, wordService)
            .Search("first", CancellationToken.None);
        var resultB = await CreateController(new FakeCurrentUserService(true, userB), settingsHandler, wordService)
            .Search("second", CancellationToken.None);

        Assert.IsType<OkObjectResult>(resultA.Result);
        Assert.IsType<OkObjectResult>(resultB.Result);
        Assert.Equal(2, profiles.ReadCount);
        Assert.Equal(("first", 1, 0), (
            wordService.Calls[0].Word,
            wordService.Calls[0].Settings.MaxSynonyms,
            wordService.Calls[0].Settings.MaxExamples));
        Assert.Equal(("second", 9, 4), (
            wordService.Calls[1].Word,
            wordService.Calls[1].Settings.MaxSynonyms,
            wordService.Calls[1].Settings.MaxExamples));
    }

    [Fact]
    public async Task Repeated_searches_resolve_settings_from_context_without_database_access()
    {
        var wordService = new CapturingWordService();
        var userId = Guid.NewGuid();
        var settings = new DictionarySettingsModel { MaxSynonyms = 2, MaxExamples = 1 };
        var profile = CreateProfile(userId, settings);
        var profiles = new InMemoryProfileRepository([profile]);
        var settingsHandler = CreateSettingsHandler(profiles);
        var controller = CreateController(new FakeCurrentUserService(true, userId), settingsHandler, wordService);

        await controller.Search("first", CancellationToken.None);
        await controller.Search("second", CancellationToken.None);

        Assert.Equal(2, wordService.Calls.Count);
        Assert.All(wordService.Calls, call => Assert.Equal(2, call.Settings.MaxSynonyms));
        Assert.All(wordService.Calls, call => Assert.Equal(1, call.Settings.MaxExamples));
        Assert.Equal(1, profiles.ReadCount);
    }

    [Fact]
    public async Task Saving_settings_updates_the_cached_values_for_following_searches()
    {
        var userId = Guid.NewGuid();
        var initial = new DictionarySettingsModel { MaxSynonyms = 1 };
        var updated = new DictionarySettingsModel { MaxSynonyms = 7, MaxExamples = 3 };
        var profiles = new InMemoryProfileRepository([CreateProfile(userId, initial)]);
        var settingsHandler = CreateSettingsHandler(profiles);

        Assert.Equal(1, (await settingsHandler.GetAsync(userId)).MaxSynonyms);
        await settingsHandler.UpdateAsync(userId, updated);
        var resolved = await settingsHandler.GetAsync(userId);

        Assert.Equal(7, resolved.MaxSynonyms);
        Assert.Equal(3, resolved.MaxExamples);
        // Get + Update are the only persistence reads; the final get is a cache hit.
        Assert.Equal(2, profiles.ReadCount);
    }

    [Fact]
    public async Task Cached_settings_expire_after_fifteen_minutes_and_reload_from_persistence()
    {
        var userId = Guid.NewGuid();
        var profiles = new InMemoryProfileRepository([CreateProfile(userId, new DictionarySettingsModel { MaxSynonyms = 2 })]);
        using var cache = new ExpiringMemoryCache();
        var handler = new DictionarySettingsHandler(profiles, new NoOpUnitOfWork(), cache);

        Assert.Equal(2, (await handler.GetAsync(userId)).MaxSynonyms);
        Assert.Equal(TimeSpan.FromMinutes(15), cache.LastExpiration);

        profiles.SetSettings(userId, new DictionarySettingsModel { MaxSynonyms = 8 });
        cache.Advance(TimeSpan.FromMinutes(16));

        Assert.Equal(8, (await handler.GetAsync(userId)).MaxSynonyms);
        Assert.Equal(2, profiles.ReadCount);
    }

    [Fact]
    public async Task Guest_search_uses_domain_defaults()
    {
        var wordService = new CapturingWordService();
        var profiles = new InMemoryProfileRepository([]);

        var result = await CreateController(
            new FakeCurrentUserService(false, null),
            CreateSettingsHandler(profiles),
            wordService)
            .Search("guest-word", CancellationToken.None);

        Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(0, profiles.ReadCount);
        Assert.Equal((5, 3, 5, 2), (
            wordService.Calls.Single().Settings.MaxSynonyms,
            wordService.Calls.Single().Settings.MaxAntonyms,
            wordService.Calls.Single().Settings.MaxRelatedWords,
            wordService.Calls.Single().Settings.MaxExamples));
    }

    [Fact]
    public async Task Authenticated_request_without_a_valid_user_id_returns_unauthorized()
    {
        var wordService = new CapturingWordService();
        var profiles = new InMemoryProfileRepository([]);

        var result = await CreateController(
            new FakeCurrentUserService(true, null),
            CreateSettingsHandler(profiles),
            wordService)
            .Search("word", CancellationToken.None);

        Assert.IsType<UnauthorizedResult>(result.Result);
        Assert.Empty(wordService.Calls);
        Assert.Equal(0, profiles.ReadCount);
    }

    [Fact]
    public void Http_current_user_service_reads_the_existing_name_identifier_claim()
    {
        var expectedUserId = Guid.NewGuid();
        var context = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
                [
                    new Claim(ClaimTypes.NameIdentifier, expectedUserId.ToString())
                ],
                authenticationType: "test"))
        };
        var currentUser = new HttpCurrentUserService(new HttpContextAccessor { HttpContext = context });

        Assert.True(currentUser.IsAuthenticated);
        Assert.Equal(expectedUserId, currentUser.UserId);
    }

    [Fact]
    public void Http_current_user_service_reports_an_invalid_authenticated_id_as_unavailable()
    {
        var context = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, "not-a-guid")],
                authenticationType: "test"))
        };
        var currentUser = new HttpCurrentUserService(new HttpContextAccessor { HttpContext = context });

        Assert.True(currentUser.IsAuthenticated);
        Assert.Null(currentUser.UserId);
    }

    private static WordsController CreateController(
        FakeCurrentUserService currentUser,
        DictionarySettingsHandler settingsHandler,
        CapturingWordService wordService)
    {
        var settingsProvider = new CurrentRequestDictionarySettingsProvider(currentUser, settingsHandler);
        var search = new SearchWordsHandler(settingsProvider, wordService);
        return new WordsController(search);
    }

    private sealed class CapturingWordService : IWordService
    {
        public List<(string Word, DictionarySettingsModel Settings)> Calls { get; } = [];

        public Task<IReadOnlyList<Card>> GetCardsAsync(
            string word,
            DictionarySettingsModel settings,
            CancellationToken cancellationToken)
        {
            Calls.Add((word, settings));
            return Task.FromResult<IReadOnlyList<Card>>([]);
        }
    }

    private static DictionarySettingsHandler CreateSettingsHandler(InMemoryProfileRepository profiles) =>
        new(profiles, new NoOpUnitOfWork(), new MemoryCache(new MemoryCacheOptions()));

    private static Profile CreateProfile(Guid userId, DictionarySettingsModel settings)
    {
        var profile = Profile.Create(userId);
        profile.Dictionary = settings;
        return profile;
    }

    private sealed record FakeCurrentUserService(bool IsAuthenticated, Guid? UserId) : ICurrentUserService;

    private sealed class NoOpUnitOfWork : IUnitOfWork
    {
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken) => Task.FromResult(1);
    }

    private sealed class InMemoryProfileRepository(IEnumerable<Profile> profiles) : IProfileRepository
    {
        private readonly Dictionary<Guid, Profile> _profilesByUserId = profiles.ToDictionary(profile => profile.UserId);
        public int ReadCount { get; private set; }

        public void SetSettings(Guid userId, DictionarySettingsModel settings) =>
            _profilesByUserId[userId].Dictionary = settings;

        public Task<Profile?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
        {
            ReadCount++;
            return Task.FromResult(_profilesByUserId.GetValueOrDefault(userId));
        }

        public Task<Profile?> GetAsync(Guid profileId, CancellationToken cancellationToken = default) =>
            Task.FromResult(_profilesByUserId.Values.FirstOrDefault(profile => profile.Id == profileId));

        public Task<Profile?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_profilesByUserId.Values.FirstOrDefault(profile => profile.Id == id));

        public Task AddAsync(Profile profile, CancellationToken cancellationToken = default)
        {
            _profilesByUserId[profile.UserId] = profile;
            return Task.CompletedTask;
        }

        public Task UpdateAsync(Profile profile, CancellationToken cancellationToken = default)
        {
            _profilesByUserId[profile.UserId] = profile;
            return Task.CompletedTask;
        }
    }

    private sealed class ExpiringMemoryCache : IMemoryCache
    {
        private readonly Dictionary<object, (object? Value, DateTimeOffset? ExpiresAt)> _entries = [];
        private DateTimeOffset _now = DateTimeOffset.UtcNow;
        public TimeSpan? LastExpiration { get; private set; }

        public bool TryGetValue(object key, out object? value)
        {
            if (_entries.TryGetValue(key, out var item) && (item.ExpiresAt is null || item.ExpiresAt > _now))
            {
                value = item.Value;
                return true;
            }
            _entries.Remove(key);
            value = null;
            return false;
        }

        public ICacheEntry CreateEntry(object key) => new Entry(key, this);
        public void Remove(object key) => _entries.Remove(key);
        public void Dispose() => _entries.Clear();
        public void Advance(TimeSpan by) => _now += by;

        private void Commit(Entry entry)
        {
            LastExpiration = entry.AbsoluteExpirationRelativeToNow;
            var expiresAt = entry.AbsoluteExpiration ?? (entry.AbsoluteExpirationRelativeToNow is { } ttl ? _now + ttl : null);
            _entries[entry.Key] = (entry.Value, expiresAt);
        }

        private sealed class Entry(object key, ExpiringMemoryCache owner) : ICacheEntry
        {
            public object Key { get; } = key;
            public object? Value { get; set; }
            public DateTimeOffset? AbsoluteExpiration { get; set; }
            public TimeSpan? AbsoluteExpirationRelativeToNow { get; set; }
            public TimeSpan? SlidingExpiration { get; set; }
            public IList<IChangeToken> ExpirationTokens { get; } = new List<IChangeToken>();
            public IList<PostEvictionCallbackRegistration> PostEvictionCallbacks { get; } = new List<PostEvictionCallbackRegistration>();
            public CacheItemPriority Priority { get; set; }
            public long? Size { get; set; }
            public void Dispose() => owner.Commit(this);
        }
    }
}
