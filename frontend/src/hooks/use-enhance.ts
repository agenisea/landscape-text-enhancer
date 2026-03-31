import { useCallback, useState } from "react";
import { useSSEStream } from "@agenisea/sse-kit/client";
import { API_BASE } from "@/lib/api";
import type { EnhanceComplete, StreamChunk, StreamError, EnhanceStreamEvent } from "@/types/api";

export function useEnhance() {
  const [streamedText, setStreamedText] = useState("");
  const [statusMessage, setStatusMessage] = useState<string | null>(null);
  const [result, setResult] = useState<EnhanceComplete | null>(null);
  const [error, setError] = useState<string | null>(null);

  const { state, start } = useSSEStream<
    { text: string },
    EnhanceComplete,
    StreamChunk,
    EnhanceStreamEvent
  >({
    endpoint: `${API_BASE}/stream`,
    method: "POST",
    headers: { "Content-Type": "application/json" },
    initialEvent: "idle",
    completeEvent: "complete",
    errorEvent: "error",
    onUpdate: (event, data) => {
      if (event === "status" && data.message) {
        setStatusMessage(data.message);
      }
      if (event === "chunk" && data.text) {
        setStreamedText((prev) => prev + data.text);
      }
    },
    onComplete: (response) => {
      setResult(response);
      setStatusMessage(null);
    },
    onError: (errorData) => {
      const streamError = errorData as unknown as StreamError;
      setError(streamError?.error ?? "Enhancement failed. Please try again.");
      setStatusMessage(null);
    },
  });

  const enhance = useCallback(
    (text: string) => {
      setStreamedText("");
      setResult(null);
      setError(null);
      setStatusMessage(null);
      start({ text });
    },
    [start]
  );

  return { streamedText, result, error, statusMessage, isStreaming: state.isStreaming, enhance };
}
