FROM golang:1.26.6-alpine@sha256:3889b425f035be855a72fb4755265311293b6d414521f0a519d819df32222d83 AS build

ARG TRAEFIK_VERSION=v3.7.10+gessec.1
ARG TRAEFIK_SOURCE_COMMIT=2a2349356c01b1b1f7ecddb0c17b30c97f5241e7

RUN apk add --no-cache ca-certificates git tzdata
WORKDIR /src
RUN git init . \
    && git remote add origin https://github.com/traefik/traefik.git \
    && git fetch --depth 1 origin "$TRAEFIK_SOURCE_COMMIT" \
    && git checkout --detach FETCH_HEAD \
    && test "$(git rev-parse HEAD)" = "$TRAEFIK_SOURCE_COMMIT"

# v3.7.10 usa x/mod 0.37.0. Trivy exige 0.40.0 para corregir
# CVE-2026-56864 y CVE-2026-56865.
RUN go mod edit -require=golang.org/x/mod@v0.40.0 \
    && go mod tidy \
    && git config user.name GESSEC \
    && git config user.email security-build@netsistemas.com \
    && git add go.mod go.sum \
    && git commit -m "patch Go modules for GESSEC" \
    && git tag "$TRAEFIK_VERSION" \
    && CGO_ENABLED=0 GOOS=linux GOARCH=amd64 go build \
      -trimpath \
      -ldflags "-s -w -X github.com/traefik/traefik/v3/pkg/version.Version=${TRAEFIK_VERSION}" \
      -o /out/traefik ./cmd/traefik

FROM alpine:3.24@sha256:28bd5fe8b56d1bd048e5babf5b10710ebe0bae67db86916198a6eec434943f8b

RUN apk upgrade --no-cache --no-progress \
    && apk add --no-cache --no-progress ca-certificates tzdata
COPY --from=build /out/traefik /usr/local/bin/traefik

EXPOSE 80 443 8883
VOLUME ["/tmp"]
ENTRYPOINT ["traefik"]
