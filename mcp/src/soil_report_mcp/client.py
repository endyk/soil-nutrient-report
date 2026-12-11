"""Typed HTTP client for the Soil Report API. Every non-2xx response raises SoilReportApiError."""

import os
from collections.abc import Mapping
from types import TracebackType
from typing import Self

import httpx
from pydantic import TypeAdapter, ValidationError

from .models import ReportRequest, ReportResponse, ReportSummary, SavedReportResponse

ENV_VAR = "SOIL_REPORT_API_URL"


class SoilReportApiError(Exception):
    """The API refused the request, or answered with something that breaks the contract."""


def _describe_problem(response: httpx.Response) -> str:
    message = f"API returned {response.status_code}"
    try:
        body = response.json()
    except ValueError:
        return f"{message}: {response.text[:300]}"
    if not isinstance(body, dict):
        return f"{message}: {response.text[:300]}"
    title = body.get("title") or body.get("detail")
    if isinstance(title, str):
        message += f": {title}"
    errors = body.get("errors")
    if isinstance(errors, dict):
        details = "; ".join(f"{key}: {' '.join(map(str, msgs))}" for key, msgs in errors.items())
        message += f" ({details})"
    return message


class SoilReportClient:
    def __init__(self, base_url: str) -> None:
        if not base_url:
            raise ValueError(f"{ENV_VAR} must not be empty.")
        self.base_url = base_url
        self._http = httpx.AsyncClient(base_url=base_url, timeout=30.0)

    @classmethod
    def from_env(cls, env: Mapping[str, str] | None = None) -> Self:
        source = os.environ if env is None else env
        base_url = source.get(ENV_VAR)
        if not base_url:
            raise ValueError(f"{ENV_VAR} is required (for example http://localhost:8081).")
        return cls(base_url)

    async def __aenter__(self) -> Self:
        return self

    async def __aexit__(
        self,
        exc_type: type[BaseException] | None,
        exc: BaseException | None,
        tb: TracebackType | None,
    ) -> None:
        await self._http.aclose()

    async def _send[T](
        self, adapter_type: type[T], method: str, path: str, body: ReportRequest | None = None
    ) -> T:
        json_body = body.model_dump(mode="json", by_alias=True, exclude_none=True) if body else None
        try:
            response = await self._http.request(method, path, json=json_body)
        except httpx.HTTPError as error:
            raise SoilReportApiError(f"Could not reach the API at {self._http.base_url}: {error}") from error
        if not response.is_success:
            raise SoilReportApiError(_describe_problem(response))
        try:
            return TypeAdapter(adapter_type).validate_python(response.json())
        except (ValidationError, ValueError) as error:
            raise SoilReportApiError(f"API response does not match the contract: {error}") from error

    async def calculate(self, request: ReportRequest) -> ReportResponse:
        return await self._send(ReportResponse, "POST", "/api/reports", request)

    async def save(self, request: ReportRequest) -> SavedReportResponse:
        return await self._send(SavedReportResponse, "POST", "/reports", request)

    async def list_reports(self) -> list[ReportSummary]:
        return await self._send(list[ReportSummary], "GET", "/reports")

    async def get(self, report_id: str) -> SavedReportResponse:
        return await self._send(SavedReportResponse, "GET", f"/reports/{report_id}")
