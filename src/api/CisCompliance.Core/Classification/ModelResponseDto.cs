using System.Text.Json.Serialization;

namespace CisCompliance.Core.Classification;

// Summary:
// Record type that matches OpenAI's JSON response for classification models.
// ClassificationService deserializes the raw JSON into this type, before
//  copying the values into the proper model.
// ClassificationService: raw text → this DTO → checked →
//  LineItemClassification.
// Confidence & Label are strings so unexpeted values can be parsed then
//  fail loudly at the service layer instead of blaming the JSON 
//  deserializer.
// Private because nothing outside of Core should depend on the model's raw
//  JSON response shape

internal sealed record ModelResponseDto(
    [property: JsonPropertyName("line_items")] IReadOnlyList<ModelLineItemDto> LineItems);

internal sealed record ModelLineItemDto(
    [property: JsonPropertyName("line_id")] string LineId,
    [property: JsonPropertyName("reasoning")] string Reasoning,
    [property: JsonPropertyName("rule_ids")] IReadOnlyList<string> RuleIds,
    [property: JsonPropertyName("confidence")] string Confidence,
    [property: JsonPropertyName("label")] string Label);
