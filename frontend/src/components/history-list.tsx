import { useState, Fragment } from "react";
import { ChevronDown, ChevronRight } from "lucide-react";
import { Button } from "@/components/ui/button";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table";
import {
  Collapsible,
  CollapsibleContent,
} from "@/components/ui/collapsible";
import { OutcomeBadge } from "@/components/outcome-badge";
import type { HistoryItem, HistoryResponse } from "@/types/api";

interface HistoryListProps {
  data: HistoryResponse | null;
  page: number;
  totalPages: number;
  isLoading: boolean;
  goToPage: (p: number) => void;
}

function truncate(text: string, max: number) {
  return text.length > max ? text.slice(0, max) + "..." : text;
}

function formatDate(iso: string) {
  return new Date(iso).toLocaleString(undefined, {
    month: "short",
    day: "numeric",
    hour: "2-digit",
    minute: "2-digit",
  });
}

function HistoryRow({ item }: { item: HistoryItem }) {
  const [isOpen, setIsOpen] = useState(false);

  return (
    <Fragment>
      <TableRow
        className="cursor-pointer hover:bg-muted/50"
        onClick={() => setIsOpen(!isOpen)}
        onKeyDown={(e) => {
          if (e.key === "Enter" || e.key === " ") {
            e.preventDefault();
            setIsOpen(!isOpen);
          }
        }}
        tabIndex={0}
        aria-expanded={isOpen}
      >
        <TableCell className="w-[40px]">
          <Button
            variant="ghost"
            size="icon"
            className="h-8 w-8"
            tabIndex={-1}
            aria-label={isOpen ? "Collapse row details" : "Expand row details"}
          >
            {isOpen
              ? <ChevronDown className="h-4 w-4" />
              : <ChevronRight className="h-4 w-4" />}
          </Button>
        </TableCell>
        <TableCell className="whitespace-nowrap text-sm">
          {formatDate(item.createdAt)}
        </TableCell>
        <TableCell>
          <OutcomeBadge outcome={item.outcome} />
        </TableCell>
        <TableCell className="text-sm">
          {truncate(item.rawText || "(empty)", 80)}
        </TableCell>
      </TableRow>
      <TableRow>
        <TableCell colSpan={4} className="p-0">
          <Collapsible open={isOpen} onOpenChange={setIsOpen}>
            <CollapsibleContent>
              <div className="bg-muted/30 p-4 space-y-3 text-sm">
                <div>
                  <p className="font-medium text-xs text-muted-foreground mb-1">Raw Input:</p>
                  <p className="whitespace-pre-wrap">{item.rawText || "(empty)"}</p>
                </div>
                {item.enhancedText && (
                  <div>
                    <p className="font-medium text-xs text-muted-foreground mb-1">Enhanced Output:</p>
                    <p className="whitespace-pre-wrap">{item.enhancedText}</p>
                  </div>
                )}
                {item.errorMessage && (
                  <div>
                    <p className="font-medium text-xs text-muted-foreground mb-1">Error:</p>
                    <p className="text-destructive">{item.errorMessage}</p>
                  </div>
                )}
                {item.model && (
                  <div className="flex gap-4 text-xs text-muted-foreground">
                    <span>Model: {item.model}</span>
                    {item.inputTokens != null && (
                      <span>Tokens: {item.inputTokens} in / {item.outputTokens} out</span>
                    )}
                    <span>Latency: {item.latencyMs}ms</span>
                  </div>
                )}
              </div>
            </CollapsibleContent>
          </Collapsible>
        </TableCell>
      </TableRow>
    </Fragment>
  );
}

export function HistoryList({ data, page, totalPages, isLoading, goToPage }: HistoryListProps) {
  if (!data || data.items.length === 0) {
    return (
      <div className="text-center text-muted-foreground py-8">
        <p className="text-sm">No enhancements yet.</p>
      </div>
    );
  }

  return (
    <div className="space-y-4" role="log" aria-label="Enhancement history">
      <h2 className="text-lg font-semibold">Recent Enhancements</h2>
      <Table>
        <TableHeader>
          <TableRow>
            <TableHead className="w-[40px]" />
            <TableHead>Date</TableHead>
            <TableHead>Status</TableHead>
            <TableHead>Note</TableHead>
          </TableRow>
        </TableHeader>
        <TableBody>
          {data.items.map((item, index) => (
            <HistoryRow key={index} item={item} />
          ))}
        </TableBody>
      </Table>

      {totalPages > 1 && (
        <div className="flex items-center justify-between">
          <Button
            size="sm"
            onClick={() => goToPage(page - 1)}
            disabled={page <= 1 || isLoading}
            aria-label="Previous page of enhancement history"
          >
            Previous
          </Button>
          <span className="text-sm text-muted-foreground" role="status" aria-live="polite">
            Page {page} of {totalPages}
          </span>
          <Button
            size="sm"
            onClick={() => goToPage(page + 1)}
            disabled={page >= totalPages || isLoading}
            aria-label="Next page of enhancement history"
          >
            Next
          </Button>
        </div>
      )}
    </div>
  );
}
