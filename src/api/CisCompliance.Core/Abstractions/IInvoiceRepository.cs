using CisCompliance.Core.Models;

namespace CisCompliance.Core.Abstractions;

// Summary:

// Defines the contract for a repository that manages invoice data, 
//  including saving, retrieving, and overriding invoice lines.
// GetbyIdAsync and OverrideLineAsync return null (not an exception) 
//  when an invoice or line doesn't exist because an interface (in Core) 
//  should not be concerned with HTTP status codes. Controllers 
//  translate null results into HTTP 404 responses.

public interface IInvoiceRepository
{
    Task SaveAsync(
        InvoiceClassificationRequest request,
        InvoiceClassificationResult result,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<StoredInvoice>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<StoredInvoice?> GetByIdAsync(string invoiceId, CancellationToken cancellationToken = default);

    Task<StoredInvoice?> OverrideLineAsync(
        string invoiceId,
        string lineId,
        ClassificationLabel newLabel,
        string reason,
        CancellationToken cancellationToken = default);
}
