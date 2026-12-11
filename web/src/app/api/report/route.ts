import { generateReport } from "@/lib/api-client";
import { parseReportInput } from "@/lib/report-input";

export async function POST(request: Request): Promise<Response> {
  const apiBaseUrl = process.env.API_BASE_URL;
  if (!apiBaseUrl) {
    return Response.json({ message: "API_BASE_URL is not configured." }, { status: 500 });
  }

  let input;
  try {
    input = parseReportInput(await request.json());
  } catch (error) {
    return Response.json({ message: error instanceof Error ? error.message : "Invalid request." }, { status: 400 });
  }

  try {
    return Response.json(await generateReport(input, apiBaseUrl));
  } catch (error) {
    console.error("Report API call failed", error);
    return Response.json({ message: "The report service is unavailable. Try again shortly." }, { status: 502 });
  }
}
