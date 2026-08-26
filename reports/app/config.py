import os
from dataclasses import dataclass
from datetime import time
from zoneinfo import ZoneInfo, ZoneInfoNotFoundError


@dataclass(frozen=True)
class Settings:
    db_host: str
    db_port: int
    db_name: str
    db_user: str
    db_password: str

    report_output_dir: str
    report_timezone: str

    auto_weekly: bool
    weekly_day: str
    weekly_hour: str
    internal_token: str
    max_report_days: int
    retention_days: int


def _env(name: str, default: str | None = None) -> str:
    value = os.getenv(name, default)
    if value is None or value == "":
        raise RuntimeError(f"Falta variable de entorno obligatoria: {name}")
    return value


def _env_bool(name: str, default: bool = False) -> bool:
    value = os.getenv(name, str(default)).strip().lower()
    return value in ("1", "true", "yes", "si", "sí", "y")


def get_settings() -> Settings:
    settings = Settings(
        db_host=_env("DB_HOST", "db"),
        db_port=int(_env("DB_PORT", "5432")),
        db_name=_env("DB_NAME", "gessec"),
        db_user=_env("DB_USER", "gessec_report"),
        db_password=_env("DB_PASSWORD", "report"),

        report_output_dir=_env("REPORT_OUTPUT_DIR", "/app/output"),
        report_timezone=_env("REPORT_TIMEZONE", "Europe/Madrid"),

        auto_weekly=_env_bool("AUTO_WEEKLY", True),
        weekly_day=_env("WEEKLY_DAY", "MONDAY"),
        weekly_hour=_env("WEEKLY_HOUR", "06:00"),
        internal_token=_env("REPORTS_INTERNAL_TOKEN"),
        max_report_days=int(_env("REPORTS_MAX_DAYS", "366")),
        retention_days=int(_env("REPORTS_RETENTION_DAYS", "365")),
    )
    if settings.weekly_day.upper() not in {
        "MONDAY", "TUESDAY", "WEDNESDAY", "THURSDAY", "FRIDAY", "SATURDAY", "SUNDAY"
    }:
        raise RuntimeError("WEEKLY_DAY debe ser un día de la semana en inglés")
    try:
        time.fromisoformat(settings.weekly_hour)
    except ValueError as exc:
        raise RuntimeError("WEEKLY_HOUR debe tener formato HH:MM") from exc
    try:
        ZoneInfo(settings.report_timezone)
    except ZoneInfoNotFoundError as exc:
        raise RuntimeError("REPORT_TIMEZONE no es una zona horaria válida") from exc
    if settings.max_report_days < 1 or settings.retention_days < 1:
        raise RuntimeError("Los límites de informes deben ser positivos")
    return settings
