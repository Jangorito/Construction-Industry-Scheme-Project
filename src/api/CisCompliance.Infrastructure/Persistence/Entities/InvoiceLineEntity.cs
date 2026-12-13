using CisCompliance.Core.Models;

namespace CisCompliance.Infrastructure.Persistence.Entities;

// Summary:
// Represents a line item on an invoice. 
// ID - The row number set by SQL Server, only used in the database, not 
//  exposed to the API.
// InvoiceId - The ID of the invoice this line belongs to, used by the 
//  database to join lines to invoices.
// LineId - The ID of the line item used by the API to identify a line.
// Invoice - Reference to the invoice as an object so you can navigate
//  from a line to its invoice and access its properties.
// Written once by SaveAsync & never changed [what the AI said]:
//  Description, AmountGbp, PredictedLabel, PredictedConfidence, Reasoning,
//  Citations
// Can change later through OverrideLineAsync [the human corrections]:
//  EffectiveLabel, IsOverridden, OverrideReason, OverriddenAtUtc

public sealed class InvoiceLineEntity
{
    public int Id { get; set; }
    public string InvoiceId { get; set; } = string.Empty;
    public InvoiceEntity Invoice { get; set; } = null!;
    public string LineId { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal AmountGbp { get; set; }
    public ClassificationLabel PredictedLabel { get; set; }
    public ConfidenceLevel PredictedConfidence { get; set; }
    public string Reasoning { get; set; } = string.Empty;
    public ClassificationLabel EffectiveLabel { get; set; }
    public bool IsOverridden { get; set; }
    public string? OverrideReason { get; set; }
    public DateTimeOffset? OverriddenAtUtc { get; set; }
    public List<RuleCitationEntity> Citations { get; set; } = new();
}
