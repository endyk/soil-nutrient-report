import { ReportWorkbench } from "@/components/report-workbench";
import { getReferenceOptions, listReports } from "@/lib/api-client";
import { apiBaseUrl } from "@/lib/route-helpers";

// The options and recent list come from the API at request time, so this page is never prerendered.
export const dynamic = "force-dynamic";

export default async function Home() {
  const base = apiBaseUrl();
  const [options, recent] = await Promise.all([getReferenceOptions(base), listReports(base)]);

  return (
    <main className="mx-auto max-w-6xl px-4 py-10">
      <h1 className="text-3xl font-bold text-stone-900">Soil Nutrient Report</h1>
      <p className="mt-2 max-w-3xl text-stone-700">
        Turn grid soil samples into an estimated value of the nutrients in a field. Sample results are averaged by acreage,
        adjusted back to the acquisition date from the field history, and only the excess over a regional baseline is valued.
      </p>
      <div className="mt-8">
        <ReportWorkbench options={options} initialRecent={recent} />
      </div>
      <p className="mt-10 text-xs text-stone-600">
        Illustrative calculation with synthetic data. Not agronomic, financial or tax advice.
      </p>
    </main>
  );
}
