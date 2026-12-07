using System.Text.Json.Serialization;

namespace CisCompliance.Core.Extraction;

// Summary:
// Record type that matches OpenAI's JSON response for extraction reply.
// InvoiceExtractionService deserializes the raw JSON into this type, before
//  copying the values into the proper model.
// InvoiceExtractionService: raw text → this DTO → checked →
//  InvoiceClassificationRequest.
// InvoiceNumber, Customer and Date are nullable because the model may not
//  extract them - anti-hallucination
// Date is string because the model may return whatever but the service
//  layer validates it and converts to DateOnly. 


internal sealed record ExtractionResponseDto(
    [property: JsonPropertyName("invoice_number")] string? InvoiceNumber,
    [property: JsonPropertyName("supplier")] string Supplier,
    [property: JsonPropertyName("customer")] string? Customer,
    [property: JsonPropertyName("date")] string? Date,
    [property: JsonPropertyName("line_items")] IReadOnlyList<ExtractionLineItemDto> LineItems);

internal sealed record ExtractionLineItemDto(
    [property: JsonPropertyName("description")] string Description,
    [property: JsonPropertyName("amount_gbp")] decimal AmountGbp);
