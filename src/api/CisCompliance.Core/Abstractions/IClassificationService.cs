using CisCompliance.Core.Models;

namespace CisCompliance.Core.Abstractions;

// Summary:
// The interface defining the promise to "classify this invoice request
//  and return the result". ClassifyController depends on this, not on
//  ClassificationService directly so the real service can be swapped out
//  for a mock in unit tests.


public interface IClassificationService
{
    Task<InvoiceClassificationResult> ClassifyAsync(
        InvoiceClassificationRequest request, CancellationToken cancellationToken = default);
}
