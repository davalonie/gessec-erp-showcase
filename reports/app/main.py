import json
import logging
import os
import secrets
from concurrent.futures import ThreadPoolExecutor
from contextlib import asynccontextmanager
from datetime import date
from pathlib import Path
from threading import Lock
from typing import Literal
from uuid import uuid4

from apscheduler.schedulers.background import BackgroundScheduler
from apscheduler.triggers.cron import CronTrigger
from fastapi import FastAPI, HTTPException, Query, Request, status
from fastapi.responses import FileResponse, JSONResponse
from opentelemetry import trace
from opentelemetry.exporter.otlp.proto.http.trace_exporter import OTLPSpanExporter
from opentelemetry.instrumentation.fastapi import FastAPIInstrumentor
from opentelemetry.instrumentation.psycopg import PsycopgInstrumentor
from opentelemetry.sdk.resources import Resource
from opentelemetry.sdk.trace import TracerProvider
from opentelemetry.sdk.trace.export import BatchSpanProcessor
from prometheus_client import CONTENT_TYPE_LATEST, Counter, Histogram, generate_latest
from starlette.responses import Response

from app.config import get_settings
from app.db import close_pool, fetch_one
from app.report_service import generate_weekly_report, get_report_path, list_generated_reports

logger = logging.getLogger("gessec.reports")
scheduler = BackgroundScheduler()
executor = ThreadPoolExecutor(max_workers=2, thread_name_prefix="report")
jobs: dict[str, dict] = {}
jobs_lock = Lock()
http_requests = Counter("gessec_reports_http_requests_total", "Peticiones HTTP", ["method", "route", "status"])
http_duration = Histogram("gessec_reports_http_duration_seconds", "Duración HTTP", ["method", "route"])


def _persist_job(job: dict) -> None:
    history = Path(get_settings().report_output_dir).resolve() / "historial_trabajos.jsonl"
    history.parent.mkdir(parents=True, exist_ok=True)
    with history.open("a", encoding="utf-8") as stream:
        stream.write(json.dumps(job, ensure_ascii=False, default=str) + "\n")


def _run_job(job_id: str, desde: date | None, hasta: date | None, previous: bool) -> None:
    with jobs_lock:
        jobs[job_id] = {"id": job_id, "estado": "EJECUTANDO"}
        _persist_job(jobs[job_id])
    try:
        result = generate_weekly_report(desde, hasta, previous)
        with jobs_lock:
            jobs[job_id] = {"id": job_id, "estado": "COMPLETADO", "resultado": result}
            _persist_job(jobs[job_id])
    except Exception:
        logger.exception("Fallo generando informe", extra={"job_id": job_id})
        with jobs_lock:
            jobs[job_id] = {"id": job_id, "estado": "ERROR", "mensaje": "No se pudo generar el informe"}
            _persist_job(jobs[job_id])


def _weekly_job() -> None:
    job_id = str(uuid4())
    executor.submit(_run_job, job_id, None, None, True)


def _start_scheduler() -> None:
    settings = get_settings()
    if not settings.auto_weekly:
        return
    hour, minute = map(int, settings.weekly_hour.split(":"))
    day = settings.weekly_day[:3].lower()
    scheduler.add_job(
        _weekly_job,
        CronTrigger(day_of_week=day, hour=hour, minute=minute, timezone=settings.report_timezone),
        id="weekly_report", replace_existing=True, max_instances=1, coalesce=True,
    )
    scheduler.start()


@asynccontextmanager
async def lifespan(_: FastAPI):
    get_settings()  # validación temprana y mensajes claros
    _start_scheduler()
    yield
    if scheduler.running:
        scheduler.shutdown(wait=True)
    executor.shutdown(wait=True, cancel_futures=False)
    close_pool()


app = FastAPI(title="GessSec Informes", version="0.1.0", lifespan=lifespan)

if endpoint := os.getenv("OTEL_EXPORTER_OTLP_ENDPOINT"):
    provider = TracerProvider(resource=Resource.create({"service.name": "gessec-reports"}))
    provider.add_span_processor(BatchSpanProcessor(OTLPSpanExporter(endpoint=endpoint)))
    trace.set_tracer_provider(provider)
    FastAPIInstrumentor.instrument_app(app)
    PsycopgInstrumentor().instrument()


@app.middleware("http")
async def require_backend_token(request: Request, call_next):
    if request.url.path in {"/health/live", "/health/ready", "/health", "/metrics"}:
        return await call_next(request)
    expected = f"Bearer {get_settings().internal_token}"
    if not secrets.compare_digest(request.headers.get("Authorization", ""), expected):
        return JSONResponse(status_code=401, content={"detail": "Credencial interna no válida."})
    with http_duration.labels(request.method, request.url.path).time():
        response = await call_next(request)
    http_requests.labels(request.method, request.url.path, response.status_code).inc()
    return response


@app.get("/metrics", include_in_schema=False)
def metrics():
    return Response(generate_latest(), media_type=CONTENT_TYPE_LATEST)


@app.get("/health/live")
def liveness():
    return {"ok": True}


@app.get("/health/ready")
@app.get("/health")
def readiness():
    try:
        return {"ok": True, "db": bool(fetch_one("SELECT 1 AS ok"))}
    except Exception as exc:
        logger.exception("Readiness sin base de datos")
        raise HTTPException(status_code=503, detail="Base de datos no disponible") from exc


@app.post("/informes/semanal", status_code=status.HTTP_202_ACCEPTED)
def generar_informe_semanal(
    desde: date | None = Query(default=None),
    hasta: date | None = Query(default=None),
    semana: Literal["actual", "anterior"] = Query(default="actual"),
):
    if bool(desde) != bool(hasta):
        raise HTTPException(status_code=400, detail="Debe indicar desde y hasta conjuntamente")
    if desde and hasta and hasta < desde:
        raise HTTPException(status_code=400, detail="La fecha hasta no puede ser menor que desde")
    if desde and hasta and (hasta - desde).days + 1 > get_settings().max_report_days:
        raise HTTPException(status_code=400, detail="El intervalo solicitado supera el máximo permitido")
    job_id = str(uuid4())
    with jobs_lock:
        jobs[job_id] = {"id": job_id, "estado": "PENDIENTE"}
        _persist_job(jobs[job_id])
    executor.submit(_run_job, job_id, desde, hasta, semana == "anterior")
    return jobs[job_id]


@app.get("/trabajos/{job_id}")
def consultar_trabajo(job_id: str):
    with jobs_lock:
        job = jobs.get(job_id)
    if job is None:
        raise HTTPException(status_code=404, detail="Trabajo no encontrado")
    return job


@app.get("/informes")
def listar_informes():
    return {"ok": True, "informes": list_generated_reports()}


@app.get("/informes/descargar/{filename}")
def descargar_informe(filename: str):
    try:
        file_path = get_report_path(filename)
        return FileResponse(file_path, filename=file_path.name, media_type="application/pdf")
    except (FileNotFoundError, ValueError) as exc:
        raise HTTPException(status_code=404, detail="Informe no encontrado") from exc
