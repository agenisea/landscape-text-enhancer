"use client";

import { useEffect } from "react";
import { TreePine } from "lucide-react";
import { EnhanceForm } from "@/components/enhance-form";
import { HistoryList } from "@/components/history-list";
import { ThemeToggle } from "@/components/ui/theme-toggle";
import { useEnhance } from "@/hooks/use-enhance";
import { useHistory } from "@/hooks/use-history";

export default function Home() {
  const enhance = useEnhance();
  const history = useHistory();

  useEffect(() => {
    if (enhance.result) {
      history.refresh();
    }
  }, [enhance.result]);

  return (
    <div className="max-w-4xl mx-auto p-6 space-y-8">
      <header className="flex items-center gap-3">
        <div
          className="flex items-center justify-center h-10 w-10 rounded-full bg-white border border-green-800 dark:bg-green-950 dark:border-green-600"
          aria-hidden="true"
        >
          <TreePine className="h-6 w-6 text-green-500 fill-green-500 stroke-green-800 dark:stroke-green-400" />
        </div>
        <h1 className="text-2xl font-semibold">Landscape Text Enhancer</h1>
        <div className="ml-auto">
          <ThemeToggle />
        </div>
      </header>
      <EnhanceForm {...enhance} />
      <HistoryList {...history} />
    </div>
  );
}
