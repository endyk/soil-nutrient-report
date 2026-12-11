import { parseReportInput } from "./report-parsers";
import type { ReportInput } from "./report-types";

class ConfigError extends Error {}
class BadRequestError extends Error {}

export function apiBaseUrl(): string {
  const value = process.env.API_BASE_URL;
  if (!value) throw new ConfigError("API_BASE_URL is not configured.");
  return value;
}

export async function readReportInput(request: Request): Promise<ReportInput> {
  try {
    return parseReportInput(await request.json());
  } catch (error) {
    throw new BadRequestError(error instanceof Error ? error.message : "Invalid request.");
  }
}

/** Maps failures to honest statuses: config 500, bad body 400, anything upstream 502 (logged, not hidden). */
export async function respond(action: () => Promise<Response>): Promise<Response> {
  try {
    return await action();
  } catch (error) {
    if (error instanceof ConfigError) return Response.json({ message: error.message }, { status: 500 });
    if (error instanceof BadRequestError) return Response.json({ message: error.message }, { status: 400 });
    console.error("Report API call failed", error);
    return Response.json({ message: "The report service is unavailable. Try again shortly." }, { status: 502 });
  }
}
