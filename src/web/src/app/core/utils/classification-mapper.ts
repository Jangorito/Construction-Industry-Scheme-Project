import { HttpErrorResponse } from '@angular/common/http';

import { ClassifyRequest, ClassifyResponse, ProblemDetails, RuleCitationDto } from '../models/classify-api.model';
import { ExtractResponse } from '../models/extract-api.model';
import { Classification, Confidence, Invoice } from '../models/invoice.model';
import { UnclassifiedInvoice } from '../models/unclassified-invoice.model';

// Summary:
// Translators for the upload → extract → classify → display journey
// (called by InvoiceStore, not by pages):
// toUnclassifiedInvoice: extract result → "not yet classified" invoice (+ ref)
// failedExtractionPlaceholder: stand-in so a failed file still gets an error row
// toClassifyRequest: package exactly what POST /api/classify accepts
// mergeClassification: join the AI's answers back onto our lines by lineId
//   (fails if any line is missing) → display Invoice
// joinCitations: citations → "R10 (CIS340)"; unresolved ones hidden
// extractErrorMessage: HTTP error (e.g. 502 problem JSON) → readable text

// Package it exactly the way /api/classify wants.
export function toClassifyRequest(raw: UnclassifiedInvoice): ClassifyRequest {
  return {
    invoiceId: raw.invoiceId,
    supplier: raw.supplier,
    customer: raw.customer,
    date: raw.date,
    lineItems: raw.lineItems.map((li) => ({ lineId: li.lineId, description: li.description, amountGbp: li.amountGbp })),
  };
}

// citation list → one string
export function joinCitations(citations: RuleCitationDto[]): string {
  const resolved = citations.filter((c) => c.resolved);
  if (resolved.length === 0) return 'No verified citations';
  return resolved.map((c) => `${c.ruleId} (${c.sourceName})`).join(', ');
}

// Staple the AI's answers back onto the lines we sent, matching by line ID.
export function mergeClassification(raw: UnclassifiedInvoice, response: ClassifyResponse): Invoice {
  const byLineId = new Map(response.lineItems.map((li) => [li.lineId, li]));

  const lines = raw.lineItems.map((li) => {
    const predicted = byLineId.get(li.lineId);
    if (!predicted) {
      throw new Error(`Classification response is missing line item '${li.lineId}'.`);
    }
    return {
      // Not cosmetic: this is what lets a just-uploaded invoice be
      // overridden before any GET /api/invoices refetch, the id sent here
      // is exactly what ClassifyController's SaveAsync persisted.
      lineId: li.lineId,
      description: li.description,
      amount: li.amountGbp,
      classification: predicted.label.toLowerCase() as Classification,
      confidence: predicted.confidence.toLowerCase() as Confidence,
      citation: joinCitations(predicted.citations),
      reasoning: predicted.reasoning,
      overridden: false,
      overrideReason: '',
    };
  });

  return { id: raw.invoiceId.toLowerCase(), ref: raw.ref, supplier: raw.supplier, date: raw.date, lines };
}

export function extractErrorMessage(err: HttpErrorResponse): string {
  const problem = err.error as ProblemDetails | undefined;
  return problem?.detail ?? problem?.title ?? err.statusText ?? 'Classification failed.';
}

// Here's what the AI read off the PDF. Give it a ref so the screen treats it like any other invoice.
export function toUnclassifiedInvoice(extracted: ExtractResponse): UnclassifiedInvoice {
  return { ...extracted, ref: extracted.invoiceId };
}

// Couldn't read this PDF. Make a stand-in so the error row has something to show." Never sent anywhere
export function failedExtractionPlaceholder(file: File): UnclassifiedInvoice {
  return {
    invoiceId: `EXTRACT-FAILED-${file.name}`,
    ref: file.name,
    supplier: file.name,
    customer: '',
    date: '',
    lineItems: [],
  };
}
