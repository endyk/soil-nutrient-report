import type { ExplainState } from "@/lib/explain-state";

interface Props {
  state: ExplainState;
  onExplain: () => void;
}

/** The "Explain this report" button and, beneath it, the checked summary, the loading state or the failure title in place. */
export function ExplainPanel({ state, onExplain }: Props) {
  const loading = state.kind === "loading";
  return (
    <section aria-label="AI explanation" aria-busy={loading} className="space-y-3">
      <button
        type="button"
        onClick={onExplain}
        disabled={loading}
        className="rounded border border-emerald-800 bg-white px-5 py-2 font-medium text-emerald-900 hover:bg-emerald-50 focus:outline-2 focus:outline-offset-2 focus:outline-emerald-700 disabled:opacity-60"
      >
        Explain this report
      </button>

      {loading && <p role="status" className="text-sm text-stone-700">Writing the explanation...</p>}

      {state.kind === "failed" && (
        <p role="alert" className="rounded-lg border border-red-300 bg-red-50 p-4 text-red-800">
          {state.title}
        </p>
      )}

      {state.kind === "done" && (
        <div className="rounded-lg border border-stone-300 bg-stone-50 p-4">
          <p className="text-xs font-medium uppercase tracking-wide text-stone-600">
            AI-generated summary. Every number was checked against the report.
          </p>
          <p className="mt-2 text-stone-900">{state.summary}</p>
          <p className="mt-2 text-xs text-stone-600">Model: {state.model}</p>
        </div>
      )}
    </section>
  );
}
