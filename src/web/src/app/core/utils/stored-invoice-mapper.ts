import { Classification, Confidence, Invoice } from '../models/invoice.model';
import { StoredInvoiceDto } from '../models/stored-invoice.model';
import { joinCitations } from './classification-mapper';

// Summary:
// Converts a stored invoice from the API (GET /api/invoices) into the
// display shape the pages were built on (from the POC).
// - classification = effectiveLabel (human override if any), lowercased
// - predictedLabel is NOT carried over: the screen can show that a line was
//   overridden and why, but not what the AI originally said [[[[[[[[TODO?]]]]]]]]
// - confidence + reasoning are still the AI's (they describe the predicted label)
// - citations joined into one string; unresolved ones are hidden
// - id lowercased for URLs; ref keeps the original invoice number

export function toInvoice(dto: StoredInvoiceDto): Invoice {
  return {
    id: dto.invoiceId.toLowerCase(),
    ref: dto.invoiceId,
    supplier: dto.supplier,
    date: dto.date,
    lines: dto.lineItems.map((li) => ({
      lineId: li.lineId,
      description: li.description,
      amount: li.amountGbp,
      classification: li.effectiveLabel.toLowerCase() as Classification,
      confidence: li.predictedConfidence.toLowerCase() as Confidence,
      citation: joinCitations(li.citations),
      reasoning: li.reasoning,
      overridden: li.isOverridden,
      overrideReason: li.overrideReason ?? '',
    })),
  };
}
