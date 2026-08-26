FROM python:3.14-alpine@sha256:05b2b8b732ecd268fee8727a369f936f022d1321b59befd13c30ede22769dcdc AS base

ENV PYTHONUNBUFFERED=1
ENV PYTHONDONTWRITEBYTECODE=1

WORKDIR /app

RUN apk upgrade --no-cache \
    && apk add --no-cache \
        libpq \
        font-dejavu \
        tzdata

COPY requirements.txt /app/requirements.txt

RUN pip install --no-cache-dir -r /app/requirements.txt

COPY app /app/app

FROM base AS validation
COPY requirements-dev.txt /app/requirements-dev.txt
RUN pip install --no-cache-dir -r /app/requirements-dev.txt
COPY tests /app/tests
RUN ruff check --target-version py311 --line-length 110 \
        --select E,F,I,B,UP --ignore E501,B008,B904 app tests \
    && PYTHONPATH=/app pytest -q tests \
    && touch /tmp/reports-validation-ok

FROM base AS runtime
# Esta copia fuerza a Docker a completar la etapa de validación antes de crear
# la imagen final, sin incluir los tests en el runtime.
COPY --from=validation /tmp/reports-validation-ok /tmp/reports-validation-ok

RUN mkdir -p /app/output

EXPOSE 8090

CMD ["uvicorn", "app.main:app", "--host", "0.0.0.0", "--port", "8090"]
