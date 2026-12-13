namespace CisCompliance.Infrastructure.Persistence.Entities;

// Summary:
// Represents a rule cited for a line item in an invoice. 
// No Id etc because it's never queried alone, only exists within the 
//  the context of its InvoiceLineEntity. It holds a classifaction time
//  snapshot of source details (title, URL, verified) so that later 
//  edits to the rules index are still audit proof.
public sealed class RuleCitationEntity
{
    public string RuleId { get; set; } = string.Empty;
    public bool Resolved { get; set; }
    public string? SourceName { get; set; }
    public string? SourceTitle { get; set; }
    public string? SourceUrl { get; set; }
    public string? Verified { get; set; }
}
