namespace AnkiWebParser.Controllers;

public sealed record DictionarySettingsRequest(
    int MaxSynonyms,
    int MaxAntonyms,
    int MaxRelatedWords,
    int MaxExamples);
