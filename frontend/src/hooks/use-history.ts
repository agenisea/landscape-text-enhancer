import { useCallback, useEffect, useState } from "react";
import { API_BASE } from "@/lib/api";
import type { HistoryResponse } from "@/types/api";

export function useHistory() {
  const [data, setData] = useState<HistoryResponse | null>(null);
  const [page, setPage] = useState(1);
  const [isLoading, setIsLoading] = useState(false);
  const pageSize = 5;

  const fetchPage = useCallback(async (p: number) => {
    setIsLoading(true);
    const res = await fetch(`${API_BASE}?page=${p}&pageSize=${pageSize}`);
    const json: HistoryResponse = await res.json();
    setData(json);
    setPage(p);
    setIsLoading(false);
  }, []);

  useEffect(() => { fetchPage(1); }, [fetchPage]);

  const refresh = useCallback(() => fetchPage(1), [fetchPage]);
  const goToPage = useCallback((p: number) => fetchPage(p), [fetchPage]);

  return {
    data,
    page,
    totalPages: data?.totalPages ?? 0,
    isLoading,
    goToPage,
    refresh,
  };
}
