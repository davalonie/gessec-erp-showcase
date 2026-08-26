import os
from datetime import UTC, date, datetime, timedelta
from pathlib import Path
from threading import Lock

from app.config import get_settings
from app.db import report_snapshot
from app.pdf_generator import generate_weekly_pdf
from app.queries import (
    get_alarmas_activas,
    get_incidencias,
    get_kilometraje,
    get_resumen,
    get_turnos,
)

_report_locks: dict[str, Lock] = {}
_report_locks_guard = Lock()


def get_current_week_range(today: date | None = None) -> tuple[date, date]:
    if today is None:
        today = date.today()

    monday = today - timedelta(days=today.weekday())
    sunday = monday + timedelta(days=6)

    return monday, sunday


def get_previous_week_range(today: date | None = None) -> tuple[date, date]:
    if today is None:
        today = date.today()

    current_monday = today - timedelta(days=today.weekday())
    previous_monday = current_monday - timedelta(days=7)
    previous_sunday = previous_monday + timedelta(days=6)

    return previous_monday, previous_sunday


def build_report_filename(desde: date, hasta: date) -> str:
    return f"informe_semanal_{desde.isoformat()}_{hasta.isoformat()}.pdf"


def generate_weekly_report(
    desde: date | None = None,
    hasta: date | None = None,
    previous_week: bool = False,
) -> dict:
    settings = get_settings()

    if desde is None or hasta is None:
        if previous_week:
            desde, hasta = get_previous_week_range()
        else:
            desde, hasta = get_current_week_range()

    if (hasta - desde).days + 1 > settings.max_report_days:
        raise ValueError(f"El intervalo máximo es de {settings.max_report_days} días")

    output_dir = Path(settings.report_output_dir).resolve()
    output_dir.mkdir(parents=True, exist_ok=True)
    output_file = output_dir / build_report_filename(desde, hasta)
    with _report_locks_guard:
        report_lock = _report_locks.setdefault(output_file.name, Lock())
    with report_lock:
        with report_snapshot(output_file.name):
            if output_file.exists():
                return _report_response(output_file, desde, hasta, {}, reused=True)
            resumen = get_resumen(desde, hasta)
            incidencias = get_incidencias(desde, hasta)
            alarmas = get_alarmas_activas(desde, hasta)
            turnos = get_turnos(desde, hasta)
            kilometraje = get_kilometraje(desde, hasta)

        temporary = output_file.with_suffix(".pdf.tmp")
        try:
            generate_weekly_pdf(
                output_path=temporary, desde=desde, hasta=hasta, resumen=resumen,
                incidencias=incidencias, alarmas=alarmas, turnos=turnos, kilometraje=kilometraje,
            )
            os.replace(temporary, output_file)
        finally:
            temporary.unlink(missing_ok=True)
        cleanup_expired_reports()
        return _report_response(output_file, desde, hasta, resumen, reused=False)


def _report_response(output_file: Path, desde: date, hasta: date, resumen: dict, reused: bool) -> dict:

    return {
        "ok": True,
        "tipo": "semanal",
        "desde": desde.isoformat(),
        "hasta": hasta.isoformat(),
        "archivo": output_file.name,
        "descarga": f"/informes/descargar/{output_file.name}",
        "generado_en": datetime.now(UTC).isoformat(timespec="seconds"),
        "reutilizado": reused,
        "resumen": resumen,
    }


def cleanup_expired_reports() -> None:
    settings = get_settings()
    cutoff = datetime.now(UTC).timestamp() - settings.retention_days * 86400
    for file in Path(settings.report_output_dir).resolve().glob("*.pdf"):
        try:
            if file.stat().st_mtime < cutoff:
                file.unlink(missing_ok=True)
        except FileNotFoundError:
            continue


def list_generated_reports() -> list[dict]:
    settings = get_settings()
    output_dir = Path(settings.report_output_dir)
    output_dir.mkdir(parents=True, exist_ok=True)

    files = sorted(output_dir.glob("*.pdf"), key=lambda p: p.stat().st_mtime, reverse=True)

    result = []
    for file in files:
        try:
            stat = file.stat()
        except FileNotFoundError:
            continue
        result.append({
            "archivo": file.name,
            "tamano_bytes": stat.st_size,
            "modificado": datetime.fromtimestamp(stat.st_mtime).isoformat(timespec="seconds"),
        })

    return result


def get_report_path(filename: str) -> Path:
    settings = get_settings()
    output_dir = Path(settings.report_output_dir).resolve()
    file_path = (output_dir / filename).resolve()

    if file_path.parent != output_dir or file_path.suffix.lower() != ".pdf" or file_path.name != filename:
        raise ValueError("Nombre de fichero no válido")

    if not file_path.exists() or not file_path.is_file():
        raise FileNotFoundError(filename)

    return file_path
