from datetime import date

from app.queries import _end_datetime_exclusive, _start_datetime


def test_intervalo_inclusivo_se_convierte_a_limite_exclusivo():
    assert _start_datetime(date(2026, 8, 1)).isoformat() == "2026-08-01T00:00:00"
    assert _end_datetime_exclusive(date(2026, 8, 1)).isoformat() == "2026-08-02T00:00:00"
