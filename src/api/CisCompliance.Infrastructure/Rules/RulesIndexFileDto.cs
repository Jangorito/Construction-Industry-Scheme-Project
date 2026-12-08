using System.Text.Json.Serialization;

namespace CisCompliance.Infrastructure.Rules;

// Summary:
// RulesIndexFileDto is the deserialized shape of cis_rules_index.json. 
// This lives in Infrastructure because it is only used by
//  FileRulesRepository, which is the only class that reads the file. It
//  converts each entry into Core's RuleDefinition so Core never sees it.
internal sealed record RulesIndexFileDto(
    [property: JsonPropertyName("rules")] IReadOnlyList<RulesIndexRuleDto> Rules);

internal sealed record RulesIndexRuleDto(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("title")] string Title,
    [property: JsonPropertyName("category")] string Category,
    [property: JsonPropertyName("source_type")] string SourceType,
    [property: JsonPropertyName("source_name")] string SourceName,
    [property: JsonPropertyName("source_title")] string SourceTitle,
    [property: JsonPropertyName("source_url")] string? SourceUrl,
    [property: JsonPropertyName("verified")] string Verified);
