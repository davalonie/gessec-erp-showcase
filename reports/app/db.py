from contextlib import contextmanager
from contextvars import ContextVar
from time import perf_counter
from typing import Any

from prometheus_client import Gauge, Histogram
from psycopg.rows import dict_row
from psycopg_pool import ConnectionPool

from app.config import get_settings

_pool: ConnectionPool | None = None
_snapshot_connection: ContextVar[Any | None] = ContextVar("report_snapshot_connection", default=None)
_pool_wait = Histogram("gessec_reports_db_pool_wait_seconds", "Espera para obtener conexión")
_sql_duration = Histogram("gessec_reports_db_sql_duration_seconds", "Ejecución SQL", ["operation"])
_pool_used = Gauge("gessec_reports_db_pool_used", "Conexiones en uso")


def _configure_connection(conn: Any) -> None:
    """Aplica límites después del handshake para ser compatible con poolers tipo PgBouncer."""
    conn.execute("SET statement_timeout TO '30s'")
    conn.execute("SET lock_timeout TO '5s'")
    conn.commit()


def get_pool() -> ConnectionPool:
    global _pool
    if _pool is None:
        settings = get_settings()
        _pool = ConnectionPool(
            conninfo=(f"host={settings.db_host} port={settings.db_port} dbname={settings.db_name} "
                      f"user={settings.db_user} password={settings.db_password} "
                      "connect_timeout=10"),
            min_size=1, max_size=5, timeout=10,
            kwargs={"row_factory": dict_row}, configure=_configure_connection, open=True,
        )
    return _pool


def close_pool() -> None:
    global _pool
    if _pool is not None:
        _pool.close()
        _pool = None


@contextmanager
def get_connection():
    current = _snapshot_connection.get()
    if current is not None:
        yield current
        return
    inicio = perf_counter()
    with get_pool().connection() as conn:
        _pool_wait.observe(perf_counter() - inicio)
        _pool_used.inc()
        try:
            with conn.transaction(force_rollback=True):
                yield conn
        finally:
            _pool_used.dec()


@contextmanager
def report_snapshot(lock_key: str | None = None):
    """Todas las consultas anidadas comparten un snapshot read-only coherente."""
    inicio = perf_counter()
    with get_pool().connection() as conn:
        _pool_wait.observe(perf_counter() - inicio)
        _pool_used.inc()
        try:
            with conn.transaction(force_rollback=True):
                conn.execute("SET TRANSACTION ISOLATION LEVEL REPEATABLE READ READ ONLY")
                if lock_key is not None:
                    conn.execute("SELECT pg_advisory_xact_lock(hashtext(%s))", (lock_key,))
                token = _snapshot_connection.set(conn)
                try:
                    yield
                finally:
                    _snapshot_connection.reset(token)
        finally:
            _pool_used.dec()


def fetch_all(sql: str, params: dict[str, Any] | None = None) -> list[dict[str, Any]]:
    with get_connection() as conn:
        with conn.cursor() as cur:
            with _sql_duration.labels("fetch_all").time():
                cur.execute(sql, params or {})
                return list(cur.fetchall())


def fetch_one(sql: str, params: dict[str, Any] | None = None) -> dict[str, Any] | None:
    with get_connection() as conn:
        with conn.cursor() as cur:
            with _sql_duration.labels("fetch_one").time():
                cur.execute(sql, params or {})
                row = cur.fetchone()
                return dict(row) if row else None
