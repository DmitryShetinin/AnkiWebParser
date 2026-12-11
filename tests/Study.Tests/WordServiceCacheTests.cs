using System.Text.Json;
using Application.Abstractions;
using Application.Dictionary.Merriam;
using Application.Merriam;
using Core.Models;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Primitives;
using Xunit;
using DictionarySettingsModel = global::DictionarySettings;

namespace Study.Tests;

public sealed class WordServiceCacheTests
{
    [Fact]
    public async Task Same_normalized_word_reuses_full_source_data_and_parses_with_each_callers_settings()
    {
        var sourceEntries = CreateDictionaryEntries();
        var client = new CapturingDictionaryClient(sourceEntries);
        using var cache = new TrackingMemoryCache();
        var service = new WordService(client, new MerriamParser(new PassThroughFormatter()), cache);
        var conciseSettings = new DictionarySettingsModel
        {
            MaxSynonyms = 1,
            MaxAntonyms = 1,
            MaxRelatedWords = 1,
            MaxExamples = 1
        };
        var detailedSettings = new DictionarySettingsModel
        {
            MaxSynonyms = 2,
            MaxAntonyms = 2,
            MaxRelatedWords = 2,
            MaxExamples = 2
        };

        var conciseCards = await service.GetCardsAsync("  PUSH ", conciseSettings, CancellationToken.None);
        var detailedCards = await service.GetCardsAsync("push", detailedSettings, CancellationToken.None);

        var concise = Assert.Single(conciseCards);
        var detailed = Assert.Single(detailedCards);
        Assert.Equal("push", client.RequestedWords.Single());
        Assert.Equal(1, client.CallCount);
        Assert.Equal("dictionary:int_thes:push", Assert.Single(cache.Keys));
        Assert.IsAssignableFrom<IReadOnlyList<MerriamEntryDto>>(cache.LastStoredValue);
        Assert.Equal(new[] { "shove" }, concise.Synonyms);
        Assert.Equal(new[] { "shove", "press" }, detailed.Synonyms);
        Assert.Equal(new[] { "pull" }, concise.Antonyms);
        Assert.Equal(new[] { "pull", "draw" }, detailed.Antonyms);
        Assert.Equal(new[] { "thrust" }, concise.RelatedWords);
        Assert.Equal(new[] { "thrust", "propel" }, detailed.RelatedWords);
        Assert.Equal(new[] { "example one" }, concise.Examples);
        Assert.Equal(new[] { "example one", "example two" }, detailed.Examples);
    }

    [Fact]
    public async Task Cached_dictionary_source_keeps_the_existing_24_hour_expiration()
    {
        var client = new CapturingDictionaryClient(CreateDictionaryEntries());
        using var cache = new TrackingMemoryCache();
        var service = new WordService(client, new MerriamParser(new PassThroughFormatter()), cache);

        await service.GetCardsAsync("push", new DictionarySettingsModel(), CancellationToken.None);

        Assert.Equal(TimeSpan.FromHours(24), cache.LastExpirationRelativeToNow);
    }

    [Fact]
    public async Task Empty_dictionary_response_is_not_cached_and_keeps_parser_error_behavior()
    {
        var client = new CapturingDictionaryClient([]);
        using var cache = new TrackingMemoryCache();
        var service = new WordService(client, new MerriamParser(new PassThroughFormatter()), cache);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.GetCardsAsync("missing", new DictionarySettingsModel(), CancellationToken.None));

        Assert.Empty(cache.Keys);
        Assert.Equal(1, client.CallCount);
    }

    private static IReadOnlyList<MerriamEntryDto> CreateDictionaryEntries()
    {
        using var sequence = JsonDocument.Parse("""
            [
              ["sense", {
                "sn": "1",
                "dt": [["text", "to push forward"], ["vis", [{"t": "example one"}, {"t": "example two"}]]],
                "syn_list": [[{"wd": "shove"}, {"wd": "press"}]],
                "ant_list": [[{"wd": "pull"}, {"wd": "draw"}]],
                "rel_list": [[{"wd": "thrust"}, {"wd": "propel"}]]
              }]
            ]
            """);

        return
        [
            new MerriamEntryDto
            {
                Meta = new MerriamMetaDto
                {
                    Id = "push",
                    Uuid = Guid.NewGuid(),
                    Src = "test"
                },
                Hwi = new MerriamHeadwordDto { Hw = "push" },
                Fl = "verb",
                Def = [new MerriamDefinitionBlockDto { Sseq = sequence.RootElement.Clone() }]
            }
        ];
    }

    private sealed class CapturingDictionaryClient(IReadOnlyList<MerriamEntryDto> entries) : IMerriamDictionaryClient
    {
        public int CallCount { get; private set; }
        public List<string> RequestedWords { get; } = [];

        public Task<IReadOnlyList<MerriamEntryDto>> GetAsync(string word, CancellationToken cancellationToken)
        {
            CallCount++;
            RequestedWords.Add(word);
            return Task.FromResult(entries);
        }
    }

    private sealed class PassThroughFormatter : IMerriamTextFormatter
    {
        public string Format(string text) => text;
    }

    private sealed class TrackingMemoryCache : IMemoryCache
    {
        private readonly Dictionary<object, object?> _values = [];
        public List<object> Keys { get; } = [];
        public object? LastStoredValue { get; private set; }
        public TimeSpan? LastExpirationRelativeToNow { get; private set; }

        public bool TryGetValue(object key, out object? value) => _values.TryGetValue(key, out value);

        public ICacheEntry CreateEntry(object key) => new TrackingCacheEntry(key, this);

        public void Remove(object key) => _values.Remove(key);

        public void Dispose() => _values.Clear();

        private void Commit(TrackingCacheEntry entry)
        {
            _values[entry.Key] = entry.Value;
            Keys.Add(entry.Key);
            LastStoredValue = entry.Value;
            LastExpirationRelativeToNow = entry.AbsoluteExpirationRelativeToNow;
        }

        private sealed class TrackingCacheEntry(object key, TrackingMemoryCache cache) : ICacheEntry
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

            public void Dispose() => cache.Commit(this);
        }
    }
}
