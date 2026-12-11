"use client";

import { useEffect, useRef } from "react";
import { prefersReducedMotion } from "@/lib/motion";
import { formatPounds, formatPrice, formatSignedPounds, formatUsd } from "@/lib/format";
import type { Report } from "@/lib/report-types";

interface Props {
  report: Report;
  /** Each change after 0 scrolls the report to the top of the viewport and focuses its heading. */
  revealKey: number;
}

export function ReportTable({ report, revealKey }: Props) {
  const sectionRef = useRef<HTMLElement>(null);
  const headingRef = useRef<HTMLHeadingElement>(null);

  useEffect(() => {
    if (revealKey === 0) return;
    sectionRef.current?.scrollIntoView({ behavior: prefersReducedMotion() ? "auto" : "smooth", block: "start" });
    headingRef.current?.focus({ preventScroll: true });
  }, [revealKey]);

  return (
    <section ref={sectionRef} aria-labelledby="report-heading" className="scroll-mt-4 rounded-lg border border-stone-300 bg-white p-6 shadow-sm">
      <h2 ref={headingRef} id="report-heading" tabIndex={-1} className="text-xl font-semibold text-stone-900 focus:outline-none">
        {report.fieldName}
      </h2>
      <p className="mt-1 text-sm text-stone-600">
        {report.region}, {formatPounds(report.acres)} acres. Acquired {report.acquisitionDate}, sampled {report.sampledOn}.
      </p>

      {report.warnings.map((warning) => (
        <p key={warning} role="status" className="mt-3 rounded border border-amber-400 bg-amber-50 px-3 py-2 text-sm text-amber-900">
          {warning}
        </p>
      ))}

      <div className="mt-4 overflow-x-auto">
        <table className="w-full text-left text-sm">
          <caption className="sr-only">Nutrient load, excess over baseline and value, by nutrient</caption>
          <thead className="border-b border-stone-300 text-stone-600">
            <tr>
              <th scope="col" className="py-2 pr-4 font-medium">Nutrient</th>
              <th scope="col" className="py-2 pr-4 text-right font-medium">Current lb/ac</th>
              <th scope="col" className="py-2 pr-4 text-right font-medium">Hindcast adj.</th>
              <th scope="col" className="py-2 pr-4 text-right font-medium">At acquisition</th>
              <th scope="col" className="py-2 pr-4 text-right font-medium">Baseline</th>
              <th scope="col" className="py-2 pr-4 text-right font-medium">Excess lb/ac</th>
              <th scope="col" className="py-2 pr-4 text-right font-medium">Excess lb</th>
              <th scope="col" className="py-2 pr-4 text-right font-medium">$/lb</th>
              <th scope="col" className="py-2 text-right font-medium">Value</th>
            </tr>
          </thead>
          <tbody>
            {report.lines.map((line) => (
              <tr key={line.nutrient} className="border-b border-stone-200 align-top">
                <th scope="row" className="py-2 pr-4 font-medium text-stone-900">
                  {line.name} <span className="font-normal text-stone-600">({line.nutrient})</span>
                </th>
                <td className="py-2 pr-4 text-right tabular-nums">{formatPounds(line.currentPoundsPerAcre)}</td>
                <td className="py-2 pr-4 text-right tabular-nums">{formatSignedPounds(line.adjustmentPoundsPerAcre)}</td>
                <td className="py-2 pr-4 text-right tabular-nums">{formatPounds(line.poundsPerAcreAtAcquisition)}</td>
                <td className="py-2 pr-4 text-right tabular-nums">{formatPounds(line.baselinePoundsPerAcre)}</td>
                <td className="py-2 pr-4 text-right tabular-nums">{formatPounds(line.excessPoundsPerAcre)}</td>
                <td className="py-2 pr-4 text-right tabular-nums">{formatPounds(line.excessTotalPounds)}</td>
                <td className="py-2 pr-4 text-right tabular-nums">
                  {formatPrice(line.pricePerPound)}
                  <span className="block text-xs text-stone-600">as of {line.priceEffectiveDate}</span>
                </td>
                <td className="py-2 text-right tabular-nums">
                  {formatUsd(line.value)}
                  {line.note && <span className="block text-xs text-stone-600">{line.note}</span>}
                </td>
              </tr>
            ))}
          </tbody>
          <tfoot>
            <tr>
              <th scope="row" colSpan={8} className="pt-3 pr-4 text-right font-semibold text-stone-900">
                Estimated total
              </th>
              <td data-testid="total-value" className="pt-3 text-right text-base font-semibold tabular-nums text-stone-900">
                {formatUsd(report.totalValue)}
              </td>
            </tr>
          </tfoot>
        </table>
      </div>

      <h3 className="mt-6 text-sm font-semibold text-stone-900">
        Illustrative straight-line amortization over {report.amortization.years} years
      </h3>
      <div className="mt-2 overflow-x-auto">
        <table className="w-full max-w-md text-left text-sm">
          <caption className="sr-only">Straight-line amortization schedule</caption>
          <thead className="border-b border-stone-300 text-stone-600">
            <tr>
              <th scope="col" className="py-1 pr-4 font-medium">Year</th>
              <th scope="col" className="py-1 pr-4 text-right font-medium">Amount</th>
              <th scope="col" className="py-1 text-right font-medium">Remaining</th>
            </tr>
          </thead>
          <tbody>
            {report.amortization.schedule.map((entry) => (
              <tr key={entry.year} className="border-b border-stone-200">
                <th scope="row" className="py-1 pr-4 font-medium text-stone-900">{entry.year}</th>
                <td className="py-1 pr-4 text-right tabular-nums">{formatUsd(entry.amount)}</td>
                <td className="py-1 text-right tabular-nums">{formatUsd(entry.remaining)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      <p className="mt-4 text-xs text-stone-600">{report.disclaimer}</p>
    </section>
  );
}
