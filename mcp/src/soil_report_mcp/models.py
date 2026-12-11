"""Pydantic models mirroring the Soil Report API JSON contract (camelCase on the wire)."""

from datetime import date, datetime
from uuid import UUID

from pydantic import BaseModel, ConfigDict
from pydantic.alias_generators import to_camel


class ApiModel(BaseModel):
    model_config = ConfigDict(alias_generator=to_camel, populate_by_name=True, extra="forbid")


class SampleRequest(ApiModel):
    latitude: float
    longitude: float
    grid_acres: float
    depth_inches: float | None = None
    ppm: dict[str, float]


class HistoryRequest(ApiModel):
    year: int
    crop: str | None = None
    yield_per_acre: float | None = None
    applied_pounds_per_acre: dict[str, float] = {}


class ReportRequest(ApiModel):
    field_name: str
    region: str
    acres: float
    acquisition_date: date
    sampled_on: date
    amortization_years: int | None = None
    samples: list[SampleRequest]
    history: list[HistoryRequest] = []


class NutrientLine(ApiModel):
    nutrient: str
    name: str
    current_pounds_per_acre: float
    adjustment_pounds_per_acre: float
    pounds_per_acre_at_acquisition: float
    baseline_pounds_per_acre: float
    excess_pounds_per_acre: float
    excess_total_pounds: float
    price_per_pound: float
    price_effective_date: date
    value: float
    note: str | None


class AmortizationYear(ApiModel):
    year: int
    amount: float
    remaining: float


class Amortization(ApiModel):
    years: int
    schedule: list[AmortizationYear]


class ReportResponse(ApiModel):
    field_name: str
    region: str
    acres: float
    acquisition_date: date
    sampled_on: date
    history_missing: bool
    lines: list[NutrientLine]
    total_value: float
    warnings: list[str]
    amortization: Amortization
    disclaimer: str


class SavedReportResponse(ApiModel):
    id: UUID
    created_at: datetime
    report: ReportResponse


class ReportSummary(ApiModel):
    id: UUID
    created_at: datetime
    field_name: str
    region: str
    total_value: float
