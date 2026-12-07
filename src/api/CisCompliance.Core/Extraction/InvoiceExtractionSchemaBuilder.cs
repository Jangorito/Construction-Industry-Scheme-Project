using System.Text.Json.Nodes;

namespace CisCompliance.Core.Extraction;

// Summary:
// Builds the strict JSON template for the AI's "read this invoice" reply.
// Similar to ClassificationSchemaBuilder, but for extraction. Build() 
//  has no parameters because the schema is fixed, it just needs to
//  extract the invoice number, supplier, customer, date and line items.  

public static class InvoiceExtractionSchemaBuilder
{
    public const string SchemaName = "cis_invoice_extraction";

    public static string Build()
    {
        var schema = new JsonObject
        {
            ["type"] = "object",
            ["properties"] = new JsonObject
            {
                // Nullable: the model must say "not on the document" rather
                // than invent a value, see InvoiceExtractionPrompt.
                ["invoice_number"] = new JsonObject { ["type"] = new JsonArray("string", "null") },
                ["supplier"] = new JsonObject { ["type"] = "string" },
                ["customer"] = new JsonObject { ["type"] = new JsonArray("string", "null") },
                ["date"] = new JsonObject { ["type"] = new JsonArray("string", "null") },
                ["line_items"] = new JsonObject
                {
                    ["type"] = "array",
                    ["items"] = new JsonObject
                    {
                        ["type"] = "object",
                        ["properties"] = new JsonObject
                        {
                            ["description"] = new JsonObject { ["type"] = "string" },
                            ["amount_gbp"] = new JsonObject { ["type"] = "number" },
                        },
                        ["required"] = new JsonArray("description", "amount_gbp"),
                        ["additionalProperties"] = false,
                    },
                },
            },
            ["required"] = new JsonArray("invoice_number", "supplier", "customer", "date", "line_items"),
            ["additionalProperties"] = false,
        };

        return schema.ToJsonString();
    }
}
