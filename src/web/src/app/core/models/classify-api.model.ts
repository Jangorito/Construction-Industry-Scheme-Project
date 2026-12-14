// Summary:
// The /api/extract response IS a ClassifyRequest (the backend returns the
// exact type /api/classify accepts). A type alias = one definition with
// two names, so they can't drift apart the way two hand-written copies could.

export interface ClassifyLineItemRequest {
  lineId: string;
  description: string;
  amountGbp: number;
}

export interface ClassifyRequest {
  invoiceId: string;
  supplier: string;
  customer: string;
  date: string;
  lineItems: ClassifyLineItemRequest[];
}

export type ApiLabel = 'Construction' | 'Services';
export type ApiConfidence = 'High' | 'Low';

export interface RuleCitationDto {
  ruleId: string;
  resolved: boolean;
  sourceName: string | null;
  sourceTitle: string | null;
  sourceUrl: string | null;
  verified: string | null;
}

export interface LineItemClassificationDto {
  lineId: string;
  label: ApiLabel;
  confidence: ApiConfidence;
  reasoning: string;
  citations: RuleCitationDto[];
}

export interface ClassifyResponse {
  invoiceId: string;
  lineItems: LineItemClassificationDto[];
}

// Shape of the RFC7807 Problem body ClassifyController returns on a 502.
export interface ProblemDetails {
  type?: string;
  title?: string;
  detail?: string;
  status?: number;
}
