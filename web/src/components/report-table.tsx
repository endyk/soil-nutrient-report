import { formatPounds, formatUsd } from "@/lib/format";
import type { Report } from "@/lib/report-types";

export function ReportTable({ report }: { report: Report }) {
  return (
    <section aria-labelledby="report-heading" className="rounded-lg border border-stone-300 bg-white p-6 shadow-sm">
      <h2 id="report-heading" className="text-xl font-semibold text-stone-900">
        {report.fieldName}
      </h2>
      <p className="mt-1 text-sm text-stone-600">
        {formatPounds(report.acres)} acres, sampled to {formatPounds(report.sampleDepthInches)} in
      </p>

      <div className="mt-4 overflow-x-auto">
        <table className="w-full text-left text-sm">
          <caption className="sr-only">Estimated residual nutrient value by nutrient</caption>
          <thead className="border-b border-stone-300 text-stone-600">
            <tr>
              <th scope="col" className="py-2 pr-4 font-medium">Nutrient</th>
              <th scope="col" className="py-2 pr-4 text-right font-medium">ppm</th>
              <th scope="col" className="py-2 pr-4 text-right font-medium">lb / acre</th>
              <th scope="col" className="py-2 pr-4 text-right font-medium">Total lb</th>
              <th scope="col" className="py-2 pr-4 text-right font-medium">$ / lb</th>
              <th scope="col" className="py-2 text-right font-medium">Value</th>
            </tr>
          </thead>
          <tbody>
            {report.lines.map((line) => (
              <tr key={line.nutrient} className="border-b border-stone-200">
                <th scope="row" className="py-2 pr-4 font-medium text-stone-900">{line.nutrient}</th>
                <td className="py-2 pr-4 text-right tabular-nums">{formatPounds(line.ppm)}</td>
                <td className="py-2 pr-4 text-right tabular-nums">{formatPounds(line.poundsPerAcre)}</td>
                <td className="py-2 pr-4 text-right tabular-nums">{formatPounds(line.totalPounds)}</td>
                <td className="py-2 pr-4 text-right tabular-nums">{formatUsd(line.pricePerPound)}</td>
                <td className="py-2 text-right tabular-nums">{formatUsd(line.value)}</td>
              </tr>
            ))}
          </tbody>
          <tfoot>
            <tr>
              <th scope="row" colSpan={5} className="pt-3 pr-4 text-right font-semibold text-stone-900">
                Estimated total
              </th>
              <td data-testid="total-value" className="pt-3 text-right text-base font-semibold tabular-nums text-stone-900">
                {formatUsd(report.totalValue)}
              </td>
            </tr>
          </tfoot>
        </table>
      </div>

      <p className="mt-4 text-xs text-stone-600">{report.disclaimer}</p>
    </section>
  );
}
