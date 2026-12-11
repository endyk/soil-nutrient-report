import { getSampleField } from "@/lib/api-client";
import { apiBaseUrl, respond } from "@/lib/route-helpers";

export function GET(): Promise<Response> {
  return respond(async () => Response.json(await getSampleField("north-80", apiBaseUrl())));
}
