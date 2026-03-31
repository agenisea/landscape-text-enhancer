// SSE event types
export type EnhanceStreamEvent =
  | "idle"
  | "status"
  | "chunk"
  | "complete"
  | "error";

// SSE data payloads
export interface StreamChunk {
  text?: string;
  message?: string;
}

// SSE complete event — matches EnhanceResponse (no interactionId per requirements)
export interface EnhanceComplete {
  enhancedText: string;
  model: string;
  inputTokens: number;
  outputTokens: number;
  latencyMs: number;
}

// SSE error event — matches ErrorResponse / PiiErrorResponse
export interface StreamError {
  error: string;
  piiTypesDetected?: string[];
}

// History — all fields present, nulls included
export interface HistoryItem {
  rawText: string;
  enhancedText: string | null;
  errorMessage: string | null;
  outcome: "Success" | "ValidationError" | "PiiRejected" | "LlmError";
  model: string | null;
  inputTokens: number | null;
  outputTokens: number | null;
  latencyMs: number;
  createdAt: string;
}

export interface HistoryResponse {
  items: HistoryItem[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}
