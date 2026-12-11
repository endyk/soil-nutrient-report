import { ReportForm } from "@/components/report-form";

export default function Home() {
  return (
    <main className="mx-auto max-w-5xl px-4 py-10">
      <h1 className="text-3xl font-bold text-stone-900">Soil Nutrient Report</h1>
      <p className="mt-2 max-w-2xl text-stone-700">
        Enter one field&apos;s soil test results (ppm) to estimate the value of the nitrogen, phosphorus and potassium
        still in the soil.
      </p>
      <div className="mt-8">
        <ReportForm />
      </div>
      <p className="mt-10 text-xs text-stone-600">
        Illustrative calculation with synthetic prices. Not agronomic, financial or tax advice.
      </p>
    </main>
  );
}
