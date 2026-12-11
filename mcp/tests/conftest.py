from typing import Any

import pytest

BASE_URL = "http://api.test"


def report_json() -> dict[str, Any]:
    return {
        "fieldName": "North 80",
        "region": "Central Plains",
        "acres": 80,
        "acquisitionDate": "2023-04-01",
        "sampledOn": "2025-03-10",
        "historyMissing": False,
        "lines": [
            {
                "nutrient": "P",
                "name": "Phosphorus",
                "currentPoundsPerAcre": 90,
                "adjustmentPoundsPerAcre": 18,
                "poundsPerAcreAtAcquisition": 108,
                "baselinePoundsPerAcre": 80,
                "excessPoundsPerAcre": 28,
                "excessTotalPounds": 2240,
                "pricePerPound": 0.85,
                "priceEffectiveDate": "2022-01-01",
                "value": 1904.00,
                "note": None,
            },
            {
                "nutrient": "N",
                "name": "Nitrogen",
                "currentPoundsPerAcre": 72,
                "adjustmentPoundsPerAcre": 160,
                "poundsPerAcreAtAcquisition": 232,
                "baselinePoundsPerAcre": 250,
                "excessPoundsPerAcre": 0,
                "excessTotalPounds": 0,
                "pricePerPound": 0.70,
                "priceEffectiveDate": "2022-01-01",
                "value": 0,
                "note": "no excess over baseline",
            },
        ],
        "totalValue": 1904.00,
        "warnings": [],
        "amortization": {
            "years": 2,
            "schedule": [
                {"year": 1, "amount": 952.00, "remaining": 952.00},
                {"year": 2, "amount": 952.00, "remaining": 0},
            ],
        },
        "disclaimer": "Illustrative calculation with synthetic data. Not agronomic, financial or tax advice.",
    }


def request_json() -> dict[str, Any]:
    return {
        "fieldName": "North 80",
        "region": "Central Plains",
        "acres": 80,
        "acquisitionDate": "2023-04-01",
        "sampledOn": "2025-03-10",
        "samples": [
            {
                "latitude": 41.5,
                "longitude": -93.6,
                "gridAcres": 80,
                "ppm": {"N": 32, "P": 40},
            }
        ],
    }


@pytest.fixture
def base_url() -> str:
    return BASE_URL
