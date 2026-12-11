import { calculateReport } from "@/lib/api-client";
import { apiBaseUrl, readReportInput, respond } from "@/lib/route-helpers";

export function POST(request: Request): Promise<Response> {
  return respond(async () => Response.json(await calculateReport(await readReportInput(request), apiBaseUrl())));
}
