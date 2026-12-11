# soil-report-mcp

Python MCP server (official `mcp` SDK 2.x) that exposes the .NET report API as four tools:
`calculate_report`, `save_report`, `list_reports`, `get_report`. Models in `src/soil_report_mcp/models.py` mirror the API JSON; any response that breaks the contract, and any non-2xx (with the API's problem details), is raised as a tool error.

```bash
cd mcp
uv venv && uv pip install -e '.[dev]'
.venv/bin/python -m pytest          # HTTP layer mocked with respx
.venv/bin/ruff check . && .venv/bin/ruff format --check .
SOIL_REPORT_API_URL=http://localhost:8081 .venv/bin/python -m soil_report_mcp.server   # stdio
```

`SOIL_REPORT_API_URL` is required; the server refuses to start without it. The repo-root `.mcp.json` registers it for Claude Code (start the stack with `docker compose up --build` first).
