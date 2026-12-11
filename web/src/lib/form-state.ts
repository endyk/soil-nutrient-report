import type { HistoryInput, ReportInput, SampleInput } from "./report-types";

/** Everything is a string while editing so a half-typed value is never coerced. Conversion happens once, on submit. */
export interface SampleRow {
  latitude: string;
  longitude: string;
  gridAcres: string;
  depthInches: string;
  ppm: Record<string, string>;
}

export interface HistoryRow {
  year: string;
  crop: string;
  yieldPerAcre: string;
  applied: Record<string, string>;
}

export interface FormState {
  fieldName: string;
  region: string;
  acres: string;
  acquisitionDate: string;
  sampledOn: string;
  amortizationYears: string;
  samples: SampleRow[];
  history: HistoryRow[];
}

function blankByCode(codes: string[]): Record<string, string> {
  return Object.fromEntries(codes.map((code) => [code, ""]));
}

export function emptySample(codes: string[]): SampleRow {
  return { latitude: "", longitude: "", gridAcres: "", depthInches: "6.75", ppm: blankByCode(codes) };
}

export function emptyHistory(codes: string[]): HistoryRow {
  return { year: "", crop: "", yieldPerAcre: "", applied: blankByCode(codes) };
}

export function emptyForm(region: string, codes: string[]): FormState {
  return {
    fieldName: "",
    region,
    acres: "",
    acquisitionDate: "",
    sampledOn: "",
    amortizationYears: "4",
    samples: [emptySample(codes)],
    history: [],
  };
}

function text(value: number | string | null): string {
  return value === null ? "" : String(value);
}

function textMap(values: Record<string, number | null>, codes: string[]): Record<string, string> {
  return Object.fromEntries(codes.map((code) => [code, text(values[code] ?? null)]));
}

export function formFromInput(input: ReportInput, codes: string[]): FormState {
  return {
    fieldName: input.fieldName,
    region: input.region,
    acres: text(input.acres),
    acquisitionDate: text(input.acquisitionDate),
    sampledOn: text(input.sampledOn),
    amortizationYears: text(input.amortizationYears),
    samples: input.samples.map((s) => ({
      latitude: text(s.latitude),
      longitude: text(s.longitude),
      gridAcres: text(s.gridAcres),
      depthInches: text(s.depthInches),
      ppm: textMap(s.ppm, codes),
    })),
    history: input.history.map((h) => ({
      year: text(h.year),
      crop: text(h.crop),
      yieldPerAcre: text(h.yieldPerAcre),
      applied: textMap(h.appliedPoundsPerAcre, codes),
    })),
  };
}

function toNumber(raw: string, label: string): number | null {
  if (raw.trim() === "") return null;
  const value = Number(raw);
  if (!Number.isFinite(value)) throw new Error(`${label} must be a number.`);
  return value;
}

function toNumberMap(values: Record<string, string>, label: string): Record<string, number | null> {
  return Object.fromEntries(Object.entries(values).map(([code, raw]) => [code, toNumber(raw, `${label} ${code}`)]));
}

function toSample(row: SampleRow, index: number): SampleInput {
  const label = `samples[${index}]`;
  return {
    latitude: toNumber(row.latitude, `${label} latitude`),
    longitude: toNumber(row.longitude, `${label} longitude`),
    gridAcres: toNumber(row.gridAcres, `${label} grid acres`),
    depthInches: toNumber(row.depthInches, `${label} depth`),
    ppm: toNumberMap(row.ppm, `${label} ppm`),
  };
}

function toHistory(row: HistoryRow, index: number): HistoryInput {
  const label = `history[${index}]`;
  return {
    year: toNumber(row.year, `${label} year`),
    crop: row.crop === "" ? null : row.crop,
    yieldPerAcre: toNumber(row.yieldPerAcre, `${label} yield`),
    appliedPoundsPerAcre: toNumberMap(row.applied, `${label} applied`),
  };
}

export function inputFromForm(form: FormState): ReportInput {
  return {
    fieldName: form.fieldName,
    region: form.region,
    acres: toNumber(form.acres, "acres"),
    acquisitionDate: form.acquisitionDate === "" ? null : form.acquisitionDate,
    sampledOn: form.sampledOn === "" ? null : form.sampledOn,
    amortizationYears: toNumber(form.amortizationYears, "amortization years"),
    samples: form.samples.map(toSample),
    history: form.history.map(toHistory),
  };
}
