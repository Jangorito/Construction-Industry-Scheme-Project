using CisCompliance.Core.Models;

namespace CisCompliance.Core.Abstractions;

// Summary:
// The interface defining the promise to "read this uploaded invoice file
//  and return it as an InvoiceClassificationRequest" (ready to send to 
//  classify).
// ExtractController depends on this, not InvoiceExtractionService directly
//  so the real service can be swapped or faked in tests.
public interface IInvoiceExtractionService
{
    Task<InvoiceClassificationRequest> ExtractAsync(
        byte[] fileBytes, string mediaType, string fileName, CancellationToken cancellationToken = default);
}
