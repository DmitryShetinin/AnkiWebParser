using Core.Models.Collection;

namespace Application.Features.Study;

public sealed record StudyCardDto(
    string ExternalId,
    string Word,
    string PartOfSpeech,
    string Definition,
    IReadOnlyList<string> Examples,
    IReadOnlyList<string> Synonyms,
    IReadOnlyList<string> Antonyms,
    IReadOnlyList<string> RelatedWords,
    CardState State,
    int? Step,
    double? Stability,
    double? Difficulty,
    DateTimeOffset Due,
    DateTimeOffset? LastReview,
    double Retrievability);
