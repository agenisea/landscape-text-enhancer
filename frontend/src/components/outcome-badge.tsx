import { Badge } from "@/components/ui/badge";

const outcomeStyles: Record<string, string> = {
  Success: "bg-[var(--success)] text-[var(--success-foreground)]",
  ValidationError: "bg-muted text-muted-foreground",
  PiiRejected: "bg-[var(--warning)] text-[var(--warning-foreground)]",
  LlmError: "bg-[var(--error)] text-[var(--error-foreground)]",
};

const outcomeLabels: Record<string, string> = {
  Success: "Success",
  ValidationError: "Validation",
  PiiRejected: "PII Rejected",
  LlmError: "LLM Error",
};

export function OutcomeBadge({ outcome }: { outcome: string }) {
  return (
    <Badge className={outcomeStyles[outcome] ?? "bg-muted text-muted-foreground"}>
      {outcomeLabels[outcome] ?? outcome}
    </Badge>
  );
}
