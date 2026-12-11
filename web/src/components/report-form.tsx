"use client";

import type { FormEvent } from "react";
import { FadingNote } from "./fading-note";
import { emptyHistory, emptySample, type FormState } from "@/lib/form-state";
import type { FieldErrors, ReferenceOptions } from "@/lib/report-types";

/** A transient status line; a new `id` restarts its timer. */
export interface Note {
  id: number;
  text: string;
}

interface Props {
  options: ReferenceOptions;
  form: FormState;
  errors: FieldErrors;
  busy: boolean;
  sampleNote: Note | null;
  onSampleNoteExpire: () => void;
  onChange: (form: FormState) => void;
  onSubmit: () => void;
  onLoadSample: () => void;
}

const INPUT =
  "w-full rounded border border-stone-400 px-2 py-1.5 text-stone-900 focus:outline-2 focus:outline-offset-1 focus:outline-emerald-700 aria-invalid:border-red-700";
const PRESS =
  "transition-[background-color,border-color,transform] duration-150 ease-out active:scale-[0.97] motion-reduce:active:scale-100";
const BUTTON_SECONDARY =
  `rounded border border-stone-400 px-3 py-1.5 text-sm text-stone-800 hover:bg-stone-100 focus:outline-2 focus:outline-offset-2 focus:outline-emerald-700 ${PRESS}`;
const BUTTON_SOFT =
  `inline-flex items-center gap-1.5 rounded-md border border-emerald-200 bg-emerald-50 px-3 py-1.5 text-sm font-medium text-emerald-800 shadow-sm shadow-emerald-900/10 hover:border-emerald-300 hover:bg-emerald-100 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-emerald-700 disabled:cursor-not-allowed disabled:opacity-60 disabled:hover:border-emerald-200 disabled:hover:bg-emerald-50 disabled:active:scale-100 ${PRESS}`;

function PlusIcon() {
  return (
    <svg aria-hidden="true" width="14" height="14" viewBox="0 0 14 14" fill="none" stroke="currentColor" strokeWidth="1.75" strokeLinecap="round">
      <path d="M7 2v10M2 7h10" />
    </svg>
  );
}

interface CellProps {
  label: string;
  value: string;
  errorKey: string;
  errors: FieldErrors;
  onChange: (value: string) => void;
  type?: "text" | "number" | "date";
}

function Cell({ label, value, errorKey, errors, onChange, type = "number" }: CellProps) {
  const messages = errors[errorKey];
  return (
    <input
      aria-label={label}
      type={type}
      step={type === "number" ? "any" : undefined}
      value={value}
      onChange={(e) => onChange(e.target.value)}
      aria-invalid={messages ? true : undefined}
      title={messages?.join(" ")}
      className={INPUT}
    />
  );
}

function LabelledField({ label, errorKey, errors, children }: { label: string; errorKey: string; errors: FieldErrors; children: React.ReactNode }) {
  const messages = errors[errorKey];
  return (
    <div>
      <label className="block text-sm font-medium text-stone-800">
        {label}
        <div className="mt-1 font-normal">{children}</div>
      </label>
      {messages && <p className="mt-1 text-sm text-red-700">{messages.join(" ")}</p>}
    </div>
  );
}

export function ReportForm({ options, form, errors, busy, sampleNote, onSampleNoteExpire, onChange, onSubmit, onLoadSample }: Props) {
  const codes = options.nutrients.map((n) => n.code);
  const set = <K extends keyof FormState>(key: K, value: FormState[K]) => onChange({ ...form, [key]: value });

  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    onSubmit();
  }

  return (
    <form onSubmit={submit} noValidate className="space-y-6 rounded-lg border border-stone-300 bg-white p-6 shadow-sm">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h2 className="text-lg font-semibold text-stone-900">Field and soil test</h2>
        <button type="button" onClick={onLoadSample} disabled={busy} className={BUTTON_SOFT}>
          Load North 80 sample
        </button>
      </div>
      {sampleNote !== null && (
        <FadingNote key={sampleNote.id} text={sampleNote.text} className="-mt-4 text-sm text-emerald-800" onExpire={onSampleNoteExpire} />
      )}

      <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
        <LabelledField label="Field name" errorKey="fieldName" errors={errors}>
          <Cell label="Field name" type="text" value={form.fieldName} errorKey="fieldName" errors={errors} onChange={(v) => set("fieldName", v)} />
        </LabelledField>
        <LabelledField label="Region" errorKey="region" errors={errors}>
          <select
            aria-label="Region"
            value={form.region}
            onChange={(e) => set("region", e.target.value)}
            aria-invalid={errors.region ? true : undefined}
            className={INPUT}
          >
            {options.regions.map((r) => (
              <option key={r} value={r}>{r}</option>
            ))}
          </select>
        </LabelledField>
        <LabelledField label="Field acres" errorKey="acres" errors={errors}>
          <Cell label="Field acres" value={form.acres} errorKey="acres" errors={errors} onChange={(v) => set("acres", v)} />
        </LabelledField>
        <LabelledField label="Acquisition date" errorKey="acquisitionDate" errors={errors}>
          <Cell label="Acquisition date" type="date" value={form.acquisitionDate} errorKey="acquisitionDate" errors={errors} onChange={(v) => set("acquisitionDate", v)} />
        </LabelledField>
        <LabelledField label="Sampled on" errorKey="sampledOn" errors={errors}>
          <Cell label="Sampled on" type="date" value={form.sampledOn} errorKey="sampledOn" errors={errors} onChange={(v) => set("sampledOn", v)} />
        </LabelledField>
        <LabelledField label="Amortization years" errorKey="amortizationYears" errors={errors}>
          <Cell label="Amortization years" value={form.amortizationYears} errorKey="amortizationYears" errors={errors} onChange={(v) => set("amortizationYears", v)} />
        </LabelledField>
      </div>

      <details open className="rounded border border-stone-300 p-3">
        <summary className="cursor-pointer text-sm font-semibold text-stone-900">Grid samples ({form.samples.length})</summary>
        {errors.samples && <p className="mt-2 text-sm text-red-700">{errors.samples.join(" ")}</p>}
        <div className="mt-3 overflow-x-auto">
          <table className="w-full min-w-[56rem] text-left text-sm">
            <caption className="sr-only">Grid samples: GPS point, grid size, depth and ppm per nutrient</caption>
            <thead className="text-stone-600">
              <tr>
                <th scope="col" className="pr-2 font-medium">#</th>
                <th scope="col" className="pr-2 font-medium">Latitude</th>
                <th scope="col" className="pr-2 font-medium">Longitude</th>
                <th scope="col" className="pr-2 font-medium">Grid ac</th>
                <th scope="col" className="pr-2 font-medium">Depth in</th>
                {codes.map((code) => (
                  <th key={code} scope="col" className="pr-2 font-medium">{code} ppm</th>
                ))}
                <th scope="col" className="font-medium"><span className="sr-only">Remove</span></th>
              </tr>
            </thead>
            <tbody>
              {form.samples.map((row, i) => {
                const update = (patch: Partial<typeof row>) =>
                  set("samples", form.samples.map((s, j) => (j === i ? { ...s, ...patch } : s)));
                const path = `samples[${i}]`;
                return (
                  <tr key={i}>
                    <td className="py-1 pr-2 text-stone-600">{i + 1}</td>
                    <td className="py-1 pr-2"><Cell label={`Sample ${i + 1} latitude`} value={row.latitude} errorKey={`${path}.latitude`} errors={errors} onChange={(v) => update({ latitude: v })} /></td>
                    <td className="py-1 pr-2"><Cell label={`Sample ${i + 1} longitude`} value={row.longitude} errorKey={`${path}.longitude`} errors={errors} onChange={(v) => update({ longitude: v })} /></td>
                    <td className="py-1 pr-2"><Cell label={`Sample ${i + 1} grid acres`} value={row.gridAcres} errorKey={`${path}.gridAcres`} errors={errors} onChange={(v) => update({ gridAcres: v })} /></td>
                    <td className="py-1 pr-2"><Cell label={`Sample ${i + 1} depth`} value={row.depthInches} errorKey={`${path}.depthInches`} errors={errors} onChange={(v) => update({ depthInches: v })} /></td>
                    {codes.map((code) => (
                      <td key={code} className="py-1 pr-2">
                        <Cell label={`Sample ${i + 1} ${code} ppm`} value={row.ppm[code] ?? ""} errorKey={`${path}.ppm.${code}`} errors={errors} onChange={(v) => update({ ppm: { ...row.ppm, [code]: v } })} />
                      </td>
                    ))}
                    <td className="py-1">
                      <button type="button" aria-label={`Remove sample ${i + 1}`} onClick={() => set("samples", form.samples.filter((_, j) => j !== i))} className={BUTTON_SECONDARY}>
                        Remove
                      </button>
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
        <button type="button" onClick={() => set("samples", [...form.samples, emptySample(codes)])} className={`${BUTTON_SOFT} mt-2`}>
          <PlusIcon />
          Add sample
        </button>
      </details>

      <details open className="rounded border border-stone-300 p-3">
        <summary className="cursor-pointer text-sm font-semibold text-stone-900">Field history since acquisition ({form.history.length})</summary>
        <p className="mt-2 text-xs text-stone-600">Optional. Fertilizer applied (lb/ac) and the crop and yield for each year. Leave crop blank for a fallow year.</p>
        <div className="mt-3 overflow-x-auto">
          {form.history.length > 0 && (
            <table className="w-full table-fixed text-left text-sm">
              <colgroup>
                <col className="w-[5.25rem]" />
                <col className="w-36" />
                <col className="w-[5.5rem]" />
                {codes.map((code) => (
                  <col key={code} className="w-[5.5rem]" />
                ))}
                <col className="w-24" />
              </colgroup>
              <caption className="sr-only">Field history: crop, yield and fertilizer applied per year</caption>
              <thead className="text-stone-600">
                <tr>
                  <th scope="col" className="whitespace-nowrap pr-2 font-medium">Year</th>
                  <th scope="col" className="whitespace-nowrap pr-2 font-medium">Crop</th>
                  <th scope="col" className="whitespace-nowrap pr-2 font-medium">Yield / ac</th>
                  {codes.map((code) => (
                    <th key={code} scope="col" className="whitespace-nowrap pr-2 font-medium">{code} applied</th>
                  ))}
                  <th scope="col" className="font-medium"><span className="sr-only">Remove</span></th>
                </tr>
              </thead>
              <tbody>
                {form.history.map((row, i) => {
                  const update = (patch: Partial<typeof row>) =>
                    set("history", form.history.map((h, j) => (j === i ? { ...h, ...patch } : h)));
                  const path = `history[${i}]`;
                  return (
                    <tr key={i}>
                      <td className="py-1 pr-2"><Cell label={`History ${i + 1} year`} value={row.year} errorKey={`${path}.year`} errors={errors} onChange={(v) => update({ year: v })} /></td>
                      <td className="py-1 pr-2">
                        <select aria-label={`History ${i + 1} crop`} value={row.crop} onChange={(e) => update({ crop: e.target.value })} aria-invalid={errors[`${path}.crop`] ? true : undefined} title={errors[`${path}.crop`]?.join(" ")} className={INPUT}>
                          <option value="">Fallow</option>
                          {options.crops.map((c) => (
                            <option key={c} value={c}>{c}</option>
                          ))}
                        </select>
                      </td>
                      <td className="py-1 pr-2"><Cell label={`History ${i + 1} yield`} value={row.yieldPerAcre} errorKey={`${path}.yieldPerAcre`} errors={errors} onChange={(v) => update({ yieldPerAcre: v })} /></td>
                      {codes.map((code) => (
                        <td key={code} className="py-1 pr-2">
                          <Cell label={`History ${i + 1} ${code} applied`} value={row.applied[code] ?? ""} errorKey={`${path}.appliedPoundsPerAcre.${code}`} errors={errors} onChange={(v) => update({ applied: { ...row.applied, [code]: v } })} />
                        </td>
                      ))}
                      <td className="py-1">
                        <button type="button" aria-label={`Remove history year ${i + 1}`} onClick={() => set("history", form.history.filter((_, j) => j !== i))} className={BUTTON_SECONDARY}>
                          Remove
                        </button>
                      </td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
          )}
        </div>
        <button type="button" onClick={() => set("history", [...form.history, emptyHistory(codes)])} className={`${BUTTON_SOFT} mt-2`}>
          <PlusIcon />
          Add history year
        </button>
      </details>

      <button
        type="submit"
        disabled={busy}
        className="rounded bg-emerald-800 px-5 py-2 font-medium text-white hover:bg-emerald-900 focus:outline-2 focus:outline-offset-2 focus:outline-emerald-700 disabled:opacity-60 transition-[background-color,transform] duration-[160ms] ease-out active:scale-[0.97] motion-reduce:active:scale-100"
      >
        {busy ? "Working..." : "Calculate report"}
      </button>
    </form>
  );
}
