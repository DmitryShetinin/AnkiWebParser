public sealed record ProfileSettingsResponse(
    string Username,
    string Email,
    string? Avatar,
    int MaxSynonyms,
    int MaxAntonyms,
    int MaxRelatedWords,
    int MaxExamples,
    int CardStyle,
    string Theme);
