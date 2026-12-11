/** Mirrors `ReportResponse` from the API (api/src/SoilReport.Api/Contracts/ReportResponse.cs). */
export type Nutrient = "Nitrogen" | "Phosphorus" | "Potassium";

export interface NutrientLine {
  nutrient: Nutrient;
  ppm: number;
  poundsPerAcre: number;
  totalPounds: number;
  pricePerPound: number;
  value: number;
}

export interface Report {
  fieldName: string;
  acres: number;
  sampleDepthInches: number;
  lines: NutrientLine[];
  totalValue: number;
  disclaimer: string;
}

/** Field keys the API reports validation errors against. */
export type FieldKey = "fieldName" | "acres" | "sampleDepthInches" | "nitrogen" | "phosphorus" | "potassium";

export type FieldErrors = Partial<Record<FieldKey, string[]>>;
