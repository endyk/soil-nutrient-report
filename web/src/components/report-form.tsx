"use client";

import { useState, type FormEvent } from "react";
import type { ReportInput, ReportResult } from "@/lib/api-client";
import type { FieldErrors, FieldKey, Report } from "@/lib/report-types";
import { ReportTable } from "./report-table";

type State =
  | { status: "idle" }
  | { status: "loading" }
  | { status: "invalid"; errors: FieldErrors }
  | { status: "failed"; message: string }
  | { status: "done"; report: Report };

interface FieldDef {
  key: FieldKey;
  label: string;
  hint?: string;
  type: "text" | "number";
  defaultValue?: string;
}

const FIELDS: FieldDef[] = [
  { key: "fieldName", label: "Field name", type: "text" },
  { key: "acres", label: "Acres", type: "number" },
  { key: "sampleDepthInches", label: "Sample depth (inches)", type: "number", defaultValue: "6" },
  { key: "nitrogen", label: "Nitrogen (N), ppm", type: "number" },
  { key: "phosphorus", label: "Phosphorus (P), ppm", type: "number" },
  { key: "potassium", label: "Potassium (K), ppm", type: "number" },
];

function toNumber(raw: FormDataEntryValue | null): number | null {
  if (typeof raw !== "string" || raw.trim() === "") return null;
  return Number(raw);
}

function readInput(form: HTMLFormElement): ReportInput {
  const data = new FormData(form);
  const name = data.get("fieldName");
  return {
    fieldName: typeof name === "string" ? name : "",
    acres: toNumber(data.get("acres")),
    sampleDepthInches: toNumber(data.get("sampleDepthInches")),
    nitrogen: toNumber(data.get("nitrogen")),
    phosphorus: toNumber(data.get("phosphorus")),
    potassium: toNumber(data.get("potassium")),
  };
}

function isReportResult(value: unknown): value is ReportResult {
  return typeof value === "object" && value !== null && "kind" in value && (value.kind === "ok" || value.kind === "invalid");
}

export function ReportForm() {
  const [state, setState] = useState<State>({ status: "idle" });
  const errors: FieldErrors = state.status === "invalid" ? state.errors : {};

  async function onSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setState({ status: "loading" });
    try {
      const response = await fetch("/api/report", {
        method: "POST",
        headers: { "content-type": "application/json" },
        body: JSON.stringify(readInput(event.currentTarget)),
      });
      const body: unknown = await response.json();
      if (!response.ok) {
        const message = typeof body === "object" && body !== null && "message" in body && typeof body.message === "string"
          ? body.message
          : `Request failed (${response.status}).`;
        setState({ status: "failed", message });
        return;
      }
      if (!isReportResult(body)) throw new Error("Unexpected response from the web server.");
      setState(body.kind === "ok" ? { status: "done", report: body.report } : { status: "invalid", errors: body.errors });
    } catch (error) {
      setState({ status: "failed", message: error instanceof Error ? error.message : "Request failed." });
    }
  }

  return (
    <div className="grid gap-8 lg:grid-cols-[22rem_1fr]">
      <form onSubmit={onSubmit} noValidate className="space-y-4 rounded-lg border border-stone-300 bg-white p-6 shadow-sm">
        <h2 className="text-lg font-semibold text-stone-900">Soil test</h2>
        {FIELDS.map((field) => {
          const messages = errors[field.key];
          const errorId = `${field.key}-error`;
          return (
            <div key={field.key}>
              <label htmlFor={field.key} className="block text-sm font-medium text-stone-800">
                {field.label}
              </label>
              <input
                id={field.key}
                name={field.key}
                type={field.type}
                step={field.type === "number" ? "any" : undefined}
                inputMode={field.type === "number" ? "decimal" : undefined}
                defaultValue={field.defaultValue}
                aria-invalid={messages ? true : undefined}
                aria-describedby={messages ? errorId : undefined}
                className="mt-1 w-full rounded border border-stone-400 px-3 py-2 text-stone-900 focus:outline-2 focus:outline-offset-1 focus:outline-emerald-700 aria-invalid:border-red-700"
              />
              {messages && (
                <p id={errorId} className="mt-1 text-sm text-red-700">
                  {messages.join(" ")}
                </p>
              )}
            </div>
          );
        })}
        <button
          type="submit"
          disabled={state.status === "loading"}
          className="w-full rounded bg-emerald-800 px-4 py-2 font-medium text-white hover:bg-emerald-900 focus:outline-2 focus:outline-offset-2 focus:outline-emerald-700 disabled:opacity-60"
        >
          {state.status === "loading" ? "Calculating..." : "Calculate report"}
        </button>
      </form>

      <div aria-live="polite">
        {state.status === "idle" && (
          <p className="rounded-lg border border-dashed border-stone-400 p-6 text-stone-600">
            Enter a soil test on the left to see the estimated residual nutrient value.
          </p>
        )}
        {state.status === "loading" && <p className="p-6 text-stone-600">Calculating...</p>}
        {state.status === "invalid" && (
          <p role="alert" className="rounded-lg border border-red-300 bg-red-50 p-4 text-red-800">
            Please fix the highlighted fields and try again.
          </p>
        )}
        {state.status === "failed" && (
          <p role="alert" className="rounded-lg border border-red-300 bg-red-50 p-4 text-red-800">
            {state.message}
          </p>
        )}
        {state.status === "done" && <ReportTable report={state.report} />}
      </div>
    </div>
  );
}
