"use client";

import { useEffect, useState } from "react";
import { formatUsd } from "@/lib/format";
import type { ReportSummary } from "@/lib/report-types";

interface Props {
  reports: ReportSummary[];
  activeId: string | null;
  /** The report that was just saved: its row is lit, then fades back. */
  highlightId: string | null;
  onOpen: (id: string) => void;
}

export function RecentReports({ reports, activeId, highlightId, onOpen }: Props) {
  const [fadedId, setFadedId] = useState<string | null>(null);
  const litId = highlightId !== fadedId ? highlightId : null;

  useEffect(() => {
    if (highlightId === null) return;
    const fade = setTimeout(() => setFadedId(highlightId), 50);
    return () => clearTimeout(fade);
  }, [highlightId]);

  return (
    <section aria-labelledby="recent-heading" className="rounded-lg border border-stone-300 bg-white p-6 shadow-sm">
      <h2 id="recent-heading" className="text-lg font-semibold text-stone-900">Recent reports</h2>
      {reports.length === 0 ? (
        <p className="mt-2 text-sm text-stone-600">No saved reports yet. Calculate one and choose Save report.</p>
      ) : (
        <ul className="mt-3 divide-y divide-stone-200">
          {reports.map((r) => (
            <li
              key={r.id}
              className={`flex items-center justify-between gap-4 px-2 py-2 text-sm ${
                litId === r.id ? "bg-emerald-50" : "bg-transparent transition-colors duration-[1500ms] ease-out"
              }`}
            >
              <div>
                <p className="font-medium text-stone-900">
                  {r.fieldName} <span className="font-normal text-stone-600">({r.region})</span>
                </p>
                <p className="text-xs text-stone-600">Saved {new Date(r.createdAt).toISOString().slice(0, 16).replace("T", " ")} UTC</p>
              </div>
              <div className="flex items-center gap-4">
                <span className="tabular-nums">{formatUsd(r.totalValue)}</span>
                <button
                  type="button"
                  onClick={() => onOpen(r.id)}
                  aria-current={activeId === r.id ? "true" : undefined}
                  className="rounded border border-stone-400 px-3 py-1 text-stone-800 hover:bg-stone-100 focus:outline-2 focus:outline-offset-2 focus:outline-emerald-700 aria-[current=true]:border-emerald-700"
                >
                  Open
                </button>
              </div>
            </li>
          ))}
        </ul>
      )}
    </section>
  );
}
