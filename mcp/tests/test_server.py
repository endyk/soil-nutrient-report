from collections.abc import AsyncIterator
from contextlib import asynccontextmanager

import httpx
import respx
from mcp import Client

from soil_report_mcp.server import create_server

from .conftest import report_json, request_json

SAVED_ID = "7d0c3c52-6a3b-4d6e-9d52-0a5d3f6d9b11"


@asynccontextmanager
async def connect(base_url: str) -> AsyncIterator[Client]:
    async with Client(create_server(base_url)) as client:
        yield client


async def test_lists_exactly_the_four_tools(base_url: str) -> None:
    async with connect(base_url) as client:
        tools = await client.list_tools()

    assert sorted(t.name for t in tools.tools) == [
        "calculate_report",
        "get_report",
        "list_reports",
        "save_report",
    ]


@respx.mock
async def test_calculate_report_tool_returns_total(base_url: str) -> None:
    respx.post(f"{base_url}/api/reports").mock(return_value=httpx.Response(200, json=report_json()))

    async with connect(base_url) as client:
        result = await client.call_tool("calculate_report", {"request": request_json()})

    assert result.is_error is False
    assert result.structured_content is not None
    assert result.structured_content["totalValue"] == 1904.00


@respx.mock
async def test_save_then_get_return_the_same_totals(base_url: str) -> None:
    saved = {"id": SAVED_ID, "createdAt": "2026-12-11T14:00:00Z", "report": report_json()}
    respx.post(f"{base_url}/reports").mock(return_value=httpx.Response(201, json=saved))
    respx.get(f"{base_url}/reports/{SAVED_ID}").mock(return_value=httpx.Response(200, json=saved))

    async with connect(base_url) as client:
        created = await client.call_tool("save_report", {"request": request_json()})
        fetched = await client.call_tool("get_report", {"report_id": SAVED_ID})

    assert created.structured_content is not None and fetched.structured_content is not None
    assert (
        created.structured_content["report"]["totalValue"]
        == fetched.structured_content["report"]["totalValue"]
    )


@respx.mock
async def test_api_problem_details_become_a_tool_error(base_url: str) -> None:
    problem = {"title": "Invalid", "status": 400, "errors": {"region": ["Unknown region."]}}
    respx.post(f"{base_url}/api/reports").mock(return_value=httpx.Response(400, json=problem))

    async with connect(base_url) as client:
        result = await client.call_tool("calculate_report", {"request": request_json()})

    assert result.is_error is True
    assert "region: Unknown region." in result.content[0].text
