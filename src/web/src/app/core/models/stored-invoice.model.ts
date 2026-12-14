import { ApiConfidence, ApiLabel, RuleCitationDto } from './classify-api.model';

// Summary:
// Hand-written TypeScript mirror of the API's StoredInvoice /
// StoredLineItemClassification JSON (what GET /api/invoices returns).
// camelCase because ASP.NET's JSON uses camelCase. 
// - C# decimal → number,
// - dates → string, 
// - string? → string | null, 
// - enums → 'Construction' | 'Services'.

export interface StoredLineItemDto {
  lineId: string;
  description: string;
  amountGbp: number;
  predictedLabel: ApiLabel;
  predictedConfidence: ApiConfidence;
  reasoning: string;
  citations: RuleCitationDto[];
  effectiveLabel: ApiLabel;
  isOverridden: boolean;
  overrideReason: string | null;
  overriddenAtUtc: string | null;
}

export interface StoredInvoiceDto {
  invoiceId: string;
  supplier: string;
  customer: string;
  date: string;
  createdAtUtc: string;
  lineItems: StoredLineItemDto[];
}
