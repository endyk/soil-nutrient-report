import { explainReport } from "@/lib/api-client";
import { apiBaseUrl, readReportInput, respond } from "@/lib/route-helpers";

export function POST(request: Request): Promise<Response> {
  return respond(async () => Response.json(await explainReport(await readReportInput(request), apiBaseUrl())));
}
