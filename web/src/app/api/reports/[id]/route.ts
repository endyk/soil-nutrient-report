import { getReport } from "@/lib/api-client";
import { apiBaseUrl, respond } from "@/lib/route-helpers";

export function GET(_request: Request, context: { params: Promise<{ id: string }> }): Promise<Response> {
  return respond(async () => {
    const { id } = await context.params;
    const result = await getReport(id, apiBaseUrl());
    return result.kind === "ok" ? Response.json(result.saved) : Response.json({ message: "Report not found." }, { status: 404 });
  });
}
