import { listReports, saveReport } from "@/lib/api-client";
import { apiBaseUrl, readReportInput, respond } from "@/lib/route-helpers";

export function POST(request: Request): Promise<Response> {
  return respond(async () => Response.json(await saveReport(await readReportInput(request), apiBaseUrl())));
}

export function GET(): Promise<Response> {
  return respond(async () => Response.json(await listReports(apiBaseUrl())));
}
