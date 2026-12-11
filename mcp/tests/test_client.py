import json

import httpx
import pytest
import respx

from soil_report_mcp.client import SoilReportApiError, SoilReportClient
from soil_report_mcp.models import ReportRequest

from .conftest import report_json, request_json

SAVED_ID = "7d0c3c52-6a3b-4d6e-9d52-0a5d3f6d9b11"


def saved_json() -> dict:
    return {"id": SAVED_ID, "createdAt": "2026-12-11T14:00:00Z", "report": report_json()}


@respx.mock
async def test_calculate_posts_request_and_parses_report(base_url: str) -> None:
    route = respx.post(f"{base_url}/api/reports").mock(return_value=httpx.Response(200, json=report_json()))
    async with SoilReportClient(base_url) as client:
        report = await client.calculate(ReportRequest.model_validate(request_json()))

    assert report.total_value == 1904.00
    assert report.lines[1].note == "no excess over baseline"
    assert json.loads(route.calls.last.request.read())["fieldName"] == "North 80"


@respx.mock
async def test_save_returns_saved_report(base_url: str) -> None:
    respx.post(f"{base_url}/reports").mock(return_value=httpx.Response(201, json=saved_json()))
    async with SoilReportClient(base_url) as client:
        saved = await client.save(ReportRequest.model_validate(request_json()))

    assert str(saved.id) == SAVED_ID
    assert saved.report.total_value == 1904.00


@respx.mock
async def test_list_returns_summaries(base_url: str) -> None:
    summary = {
        "id": SAVED_ID,
        "createdAt": "2026-12-11T14:00:00Z",
        "fieldName": "North 80",
        "region": "Central Plains",
        "totalValue": 1904.00,
    }
    respx.get(f"{base_url}/reports").mock(return_value=httpx.Response(200, json=[summary]))
    async with SoilReportClient(base_url) as client:
        summaries = await client.list_reports()

    assert [s.field_name for s in summaries] == ["North 80"]


@respx.mock
async def test_get_reads_one_report(base_url: str) -> None:
    respx.get(f"{base_url}/reports/{SAVED_ID}").mock(return_value=httpx.Response(200, json=saved_json()))
    async with SoilReportClient(base_url) as client:
        saved = await client.get(SAVED_ID)

    assert saved.report.field_name == "North 80"


@respx.mock
async def test_validation_problem_details_are_surfaced(base_url: str) -> None:
    problem = {
        "title": "One or more validation errors occurred.",
        "status": 400,
        "errors": {"acres": ["Acres must be greater than zero."]},
    }
    respx.post(f"{base_url}/api/reports").mock(
        return_value=httpx.Response(400, json=problem, headers={"content-type": "application/problem+json"})
    )
    async with SoilReportClient(base_url) as client:
        with pytest.raises(SoilReportApiError) as caught:
            await client.calculate(ReportRequest.model_validate(request_json()))

    assert "400" in str(caught.value)
    assert "acres: Acres must be greater than zero." in str(caught.value)


@respx.mock
async def test_not_found_is_an_error(base_url: str) -> None:
    respx.get(f"{base_url}/reports/{SAVED_ID}").mock(
        return_value=httpx.Response(404, json={"title": "Not Found", "status": 404})
    )
    async with SoilReportClient(base_url) as client:
        with pytest.raises(SoilReportApiError, match="404"):
            await client.get(SAVED_ID)


@respx.mock
async def test_response_that_breaks_the_contract_fails_loudly(base_url: str) -> None:
    broken = report_json()
    del broken["totalValue"]
    respx.post(f"{base_url}/api/reports").mock(return_value=httpx.Response(200, json=broken))
    async with SoilReportClient(base_url) as client:
        with pytest.raises(SoilReportApiError, match="contract"):
            await client.calculate(ReportRequest.model_validate(request_json()))


def test_base_url_is_required() -> None:
    with pytest.raises(ValueError, match="SOIL_REPORT_API_URL"):
        SoilReportClient.from_env({})
