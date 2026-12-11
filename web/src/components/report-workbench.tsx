"use client";

import { useRef, useState } from "react";
import { requestExplanation, type ExplainState } from "@/lib/explain-state";
import { emptyForm, formFromInput, inputFromForm, type FormState } from "@/lib/form-state";
import { parseFieldErrors, parseReport, parseReportInput, parseReportSummaries, parseSavedReport } from "@/lib/report-parsers";
import type { FieldErrors, ReferenceOptions, Report, ReportInput, ReportSummary } from "@/lib/report-types";
import { FadingNote } from "./fading-note";
import { ExplainPanel } from "./explain-panel";
import { RecentReports } from "./recent-reports";
import { ReportForm, type Note } from "./report-form";
import { ReportTable } from "./report-table";

type Status =
  | { kind: "idle" }
  | { kind: "busy" }
  | { kind: "invalid"; errors: FieldErrors }
  | { kind: "failed"; message: string };

interface Shown {
  report: Report;
  /** Set once the report is saved (or when it was opened from Recent reports). */
  savedId: string | null;
  /** The request that produced `report`, which the server recomputes to explain it. Null for a report opened from Recent reports (only its computed lines are stored). */
  input: ReportInput | null;
}

interface Props {
  options: ReferenceOptions;
  initialRecent: ReportSummary[];
}

async function readJson(response: Response): Promise<unknown> {
  const body: unknown = await response.json();
  if (!response.ok) {
    const message = typeof body === "object" && body !== null && "message" in body && typeof body.message === "string"
      ? body.message
      : `Request failed (${response.status}).`;
    throw new Error(message);
  }
  return body;
}

function post(url: string, body: unknown): Promise<Response> {
  return fetch(url, { method: "POST", headers: { "content-type": "application/json" }, body: JSON.stringify(body) });
}

/** The route handlers return `{kind: "ok" | "invalid", ...}` envelopes; narrow them without casts. */
function readKind(body: unknown): { kind: "ok" | "invalid"; body: Record<string, unknown> } {
  if (typeof body === "object" && body !== null && !Array.isArray(body) && "kind" in body && (body.kind === "ok" || body.kind === "invalid")) {
    return { kind: body.kind, body: Object.fromEntries(Object.entries(body)) };
  }
  throw new Error("Unexpected response from the web server.");
}

export function ReportWorkbench({ options, initialRecent }: Props) {
  const codes = options.nutrients.map((n) => n.code);
  const [form, setForm] = useState<FormState>(() => emptyForm(options.regions[0] ?? "", codes));
  const [status, setStatus] = useState<Status>({ kind: "idle" });
  const [shown, setShown] = useState<Shown | null>(null);
  const [explain, setExplain] = useState<ExplainState>({ kind: "idle" });
  const [recent, setRecent] = useState<ReportSummary[]>(initialRecent);
  const [savedNote, setSavedNote] = useState<Note | null>(null);
  const [sampleNote, setSampleNote] = useState<Note | null>(null);
  const [justSavedId, setJustSavedId] = useState<string | null>(null);
  const [revealKey, setRevealKey] = useState(0);
  const noteSeq = useRef(0);
  const note = (text: string): Note => ({ id: ++noteSeq.current, text });

  const edit = (next: FormState) => {
    setSampleNote(null);
    setForm(next);
  };

  const errors: FieldErrors = status.kind === "invalid" ? status.errors : {};
  const busy = status.kind === "busy";

  async function run(action: () => Promise<void>) {
    setStatus({ kind: "busy" });
    try {
      await action();
    } catch (error) {
      setStatus({ kind: "failed", message: error instanceof Error ? error.message : "Request failed." });
    }
  }

  const loadSample = () =>
    run(async () => {
      const sample = parseReportInput(await readJson(await fetch("/api/sample")));
      if (sample.acres === null) throw new Error("The sample has no acres.");
      setForm(formFromInput(sample, codes));
      setSampleNote(note(`${sample.fieldName} sample loaded (${sample.acres} acres, ${sample.samples.length} samples). Choose Calculate report.`));
      setShown(null);
      setExplain({ kind: "idle" });
      setStatus({ kind: "idle" });
    });

  async function refreshRecent() {
    setRecent(parseReportSummaries(await readJson(await fetch("/api/reports"))));
  }

  const calculate = () =>
    run(async () => {
      setSampleNote(null);
      setSavedNote(null);
      const input = inputFromForm(form);
      const envelope = readKind(await readJson(await post("/api/report", input)));
      if (envelope.kind === "invalid") {
        setStatus({ kind: "invalid", errors: parseFieldErrors({ errors: envelope.body.errors }) });
        return;
      }
      setShown({ report: parseReport(envelope.body.report), savedId: null, input });
      setRevealKey((k) => k + 1);
      setExplain({ kind: "idle" });
      setStatus({ kind: "idle" });
    });

  const save = () =>
    run(async () => {
      const input = inputFromForm(form);
      const envelope = readKind(await readJson(await post("/api/reports", input)));
      if (envelope.kind === "invalid") {
        setStatus({ kind: "invalid", errors: parseFieldErrors({ errors: envelope.body.errors }) });
        return;
      }
      const saved = parseSavedReport(envelope.body.saved);
      setShown({ report: saved.report, savedId: saved.id, input });
      setExplain({ kind: "idle" });
      await refreshRecent();
      setJustSavedId(saved.id);
      setSavedNote(note(`Saved. ${saved.report.fieldName} is now in Recent reports.`));
      setStatus({ kind: "idle" });
    });

  const open = (id: string) =>
    run(async () => {
      const saved = parseSavedReport(await readJson(await fetch(`/api/reports/${encodeURIComponent(id)}`)));
      setShown({ report: saved.report, savedId: saved.id, input: null });
      setRevealKey((k) => k + 1);
      setSavedNote(null);
      setExplain({ kind: "idle" });
      setStatus({ kind: "idle" });
    });

  const explainReport = async (input: ReportInput) => {
    setExplain({ kind: "loading" });
    try {
      setExplain(await requestExplanation(input));
    } catch (error) {
      setExplain({ kind: "failed", title: error instanceof Error ? error.message : "Request failed." });
    }
  };

  const explainInput = shown?.input ?? null;

  return (
    <div className="space-y-8">
      <ReportForm options={options} form={form} errors={errors} busy={busy} sampleNote={sampleNote} onSampleNoteExpire={() => setSampleNote(null)} onChange={edit} onSubmit={calculate} onLoadSample={loadSample} />

      <div aria-live="polite" className="space-y-4">
        {status.kind === "invalid" && (
          <div role="alert" className="rounded-lg border border-red-300 bg-red-50 p-4 text-red-800">
            <p className="font-medium">Please fix these and try again.</p>
            <ul className="mt-1 list-disc pl-5 text-sm">
              {Object.entries(status.errors).map(([key, messages]) => (
                <li key={key}>
                  <span className="font-mono">{key}</span>: {messages.join(" ")}
                </li>
              ))}
            </ul>
          </div>
        )}
        {status.kind === "failed" && (
          <p role="alert" className="rounded-lg border border-red-300 bg-red-50 p-4 text-red-800">
            {status.message}
          </p>
        )}
        {shown === null && status.kind !== "busy" && (
          <p className="rounded-lg border border-dashed border-stone-400 p-6 text-stone-600">
            Load the North 80 sample or enter a field, then choose Calculate report.
          </p>
        )}
        {shown !== null && (
          <>
            <ReportTable report={shown.report} revealKey={revealKey} />
            {explainInput !== null && <ExplainPanel state={explain} onExplain={() => explainReport(explainInput)} />}
            <div className="flex items-center gap-4">
              <button
                type="button"
                onClick={save}
                disabled={busy || shown.savedId !== null}
                className="rounded bg-emerald-800 px-5 py-2 font-medium text-white hover:bg-emerald-900 focus:outline-2 focus:outline-offset-2 focus:outline-emerald-700 disabled:opacity-60"
              >
                {shown.savedId === null ? "Save report" : "Saved"}
              </button>
              {savedNote !== null && <FadingNote key={savedNote.id} text={savedNote.text} className="text-sm text-stone-700" onExpire={() => setSavedNote(null)} />}
            </div>
          </>
        )}
      </div>

      <RecentReports reports={recent} activeId={shown?.savedId ?? null} highlightId={justSavedId} onOpen={open} />
    </div>
  );
}

