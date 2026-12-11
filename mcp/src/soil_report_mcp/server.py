"""MCP server: four tools that call the Soil Report API over HTTP."""

from mcp.server import MCPServer
from mcp.server.mcpserver.exceptions import ToolError

from .client import SoilReportApiError, SoilReportClient
from .models import ReportRequest, ReportResponse, ReportSummary, SavedReportResponse


def create_server(base_url: str) -> MCPServer:
    server = MCPServer("soil-report")

    async def call[T](operation: str, make_call) -> T:  # noqa: ANN001
        try:
            async with SoilReportClient(base_url) as client:
                return await make_call(client)
        except SoilReportApiError as error:
            raise ToolError(f"{operation} failed: {error}") from error

    @server.tool()
    async def calculate_report(request: ReportRequest) -> ReportResponse:
        """Calculate a soil nutrient report without saving it."""
        return await call("calculate_report", lambda c: c.calculate(request))

    @server.tool()
    async def save_report(request: ReportRequest) -> SavedReportResponse:
        """Calculate a soil nutrient report and persist it. Returns the saved report with its id."""
        return await call("save_report", lambda c: c.save(request))

    @server.tool()
    async def list_reports() -> list[ReportSummary]:
        """List the 20 most recently saved reports, newest first."""
        return await call("list_reports", lambda c: c.list_reports())

    @server.tool()
    async def get_report(report_id: str) -> SavedReportResponse:
        """Fetch one saved report by id."""
        return await call("get_report", lambda c: c.get(report_id))

    return server


def main() -> None:
    create_server(SoilReportClient.from_env().base_url).run()


if __name__ == "__main__":
    main()
