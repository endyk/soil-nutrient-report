/** Liveness and readiness probe target. Deliberately does not call the API: a slow database must not restart the web app. */
export function GET(): Response {
  return Response.json({ status: "healthy" });
}
