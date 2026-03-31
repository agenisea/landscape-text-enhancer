import { useState, useCallback } from "react";
import { Copy, Check } from "lucide-react";
import { Button } from "@/components/ui/button";
import { Textarea } from "@/components/ui/textarea";
import { Card, CardContent } from "@/components/ui/card";
import { Skeleton } from "@/components/ui/skeleton";
import { ErrorBoundary } from "@/components/error-boundary";
import type { EnhanceComplete } from "@/types/api";

interface EnhanceFormProps {
  streamedText: string;
  result: EnhanceComplete | null;
  error: string | null;
  statusMessage: string | null;
  isStreaming: boolean;
  enhance: (text: string) => void;
}

export function EnhanceForm({
  streamedText,
  result,
  error,
  statusMessage,
  isStreaming,
  enhance,
}: EnhanceFormProps) {
  const [input, setInput] = useState("");
  const [copied, setCopied] = useState(false);
  const hasSubmitted = streamedText !== "" || error !== null || isStreaming;

  function handleSubmit() {
    const trimmed = input.trim();
    if (!trimmed || isStreaming) return;
    enhance(trimmed);
  }

  const handleCopy = useCallback(async () => {
    if (!streamedText) return;
    await navigator.clipboard.writeText(streamedText);
    setCopied(true);
    setTimeout(() => setCopied(false), 2000);
  }, [streamedText]);

  return (
    <div className="space-y-4">
      <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
        {/* Input textarea */}
        <div className="space-y-2">
          <label htmlFor="raw-note" className="text-sm font-medium">
            Raw Technician Note
          </label>
          <Textarea
            id="raw-note"
            aria-label="Raw technician note"
            placeholder="got to site had to mow evrything weeds bad did edgin n cleanup cust happy need come bak nxt wk for fertilizer"
            value={input}
            onChange={(e) => setInput(e.target.value)}
            rows={8}
            className="resize-none"
          />
        </div>

        {/* Output textarea */}
        <div className="space-y-2">
          <span id="enhanced-output-label" className="text-sm font-medium">Enhanced Output</span>
          <ErrorBoundary>
            <div
              role="status"
              aria-live="polite"
              aria-labelledby="enhanced-output-label"
              className="relative"
            >
              {!hasSubmitted ? (
                <Textarea
                  id="enhanced-output"
                  readOnly
                  rows={8}
                  placeholder="Enhanced text will appear here..."
                  className="resize-none opacity-50"
                />
              ) : isStreaming && !streamedText ? (
                <div className="space-y-2 p-3 border rounded-md min-h-[192px]">
                  <span className="sr-only">Loading enhanced text...</span>
                  <Skeleton className="h-3 w-3/4" />
                  <Skeleton className="h-3 w-1/2" />
                  <Skeleton className="h-3 w-2/3" />
                </div>
              ) : error ? (
                <Textarea
                  id="enhanced-output"
                  readOnly
                  rows={8}
                  value={error}
                  aria-invalid="true"
                  aria-describedby="error-message"
                  className="resize-none border-destructive text-destructive"
                />
              ) : (
                <>
                  <Textarea
                    id="enhanced-output"
                    readOnly
                    rows={8}
                    value={streamedText}
                    className="resize-none"
                  />
                  {streamedText && !isStreaming && (
                    <Button
                      variant="ghost"
                      size="icon"
                      className="absolute top-2 right-2 h-8 w-8"
                      onClick={handleCopy}
                      aria-label={copied ? "Copied" : "Copy enhanced text"}
                    >
                      {copied ? (
                        <Check className="h-4 w-4 text-green-500" aria-hidden="true" />
                      ) : (
                        <Copy className="h-4 w-4" aria-hidden="true" />
                      )}
                    </Button>
                  )}
                </>
              )}
            </div>
          </ErrorBoundary>
        </div>
      </div>

      {/* Submit button */}
      <Button
        onClick={handleSubmit}
        disabled={isStreaming || !input.trim()}
        aria-label={isStreaming ? "Enhancing text" : "Enhance text"}
        aria-busy={isStreaming}
      >
        {isStreaming ? "Enhancing..." : "Enhance"}
      </Button>

      {/* Status indicator */}
      {statusMessage && (
        <p
          className="text-sm text-muted-foreground animate-pulse"
          aria-busy="true"
        >
          {statusMessage}
          <span className="sr-only">Processing</span>
        </p>
      )}

      {/* Response details */}
      {result && (
        <Card className="w-fit">
          <CardContent className="flex gap-4 text-xs text-muted-foreground py-2 px-3">
            <span className="font-medium">Response Details:</span>
            <span>Model: {result.model}</span>
            <span>Tokens: {result.inputTokens} in / {result.outputTokens} out</span>
            <span>Latency: {result.latencyMs}ms</span>
          </CardContent>
        </Card>
      )}
    </div>
  );
}
