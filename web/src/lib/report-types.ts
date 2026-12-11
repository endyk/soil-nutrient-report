/** Mirrors the API contracts in api/src/SoilReport.Api/Contracts/ReportResponse.cs and the request records in SoilReport.Application. */

export interface NutrientOption {
  code: string;
  name: string;
}

export interface ReferenceOptions {
  nutrients: NutrientOption[];
  regions: string[];
  crops: string[];
}

export interface NutrientLine {
  nutrient: string;
  name: string;
  currentPoundsPerAcre: number;
  adjustmentPoundsPerAcre: number;
  poundsPerAcreAtAcquisition: number;
  baselinePoundsPerAcre: number;
  excessPoundsPerAcre: number;
  excessTotalPounds: number;
  pricePerPound: number;
  priceEffectiveDate: string;
  value: number;
  note: string | null;
}

export interface AmortizationEntry {
  year: number;
  amount: number;
  remaining: number;
}

export interface Report {
  fieldName: string;
  region: string;
  acres: number;
  acquisitionDate: string;
  sampledOn: string;
  historyMissing: boolean;
  lines: NutrientLine[];
  totalValue: number;
  warnings: string[];
  amortization: { years: number; schedule: AmortizationEntry[] };
  disclaimer: string;
}

export interface SavedReport {
  id: string;
  createdAt: string;
  report: Report;
}

export interface ReportSummary {
  id: string;
  createdAt: string;
  fieldName: string;
  region: string;
  totalValue: number;
}

/** `null` means "not provided": the API reports it as a field error rather than us guessing a value. */
export interface SampleInput {
  latitude: number | null;
  longitude: number | null;
  gridAcres: number | null;
  depthInches: number | null;
  ppm: Record<string, number | null>;
}

export interface HistoryInput {
  year: number | null;
  crop: string | null;
  yieldPerAcre: number | null;
  appliedPoundsPerAcre: Record<string, number | null>;
}

export interface ReportInput {
  fieldName: string;
  region: string;
  acres: number | null;
  acquisitionDate: string | null;
  sampledOn: string | null;
  amortizationYears: number | null;
  samples: SampleInput[];
  history: HistoryInput[];
}

/** Keys are JSON paths such as `acres` or `samples[0].ppm.N`, exactly as the API reports them. */
export type FieldErrors = Record<string, string[]>;

/** POST /api/reports/explain: the report the server recomputed, the checked summary, and the model that wrote it. */
export interface Explanation {
  report: Report;
  summary: string;
  model: string;
}
