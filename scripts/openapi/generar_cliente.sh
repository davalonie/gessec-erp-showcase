#!/usr/bin/env bash
set -euo pipefail

repo_dir="$(git rev-parse --show-toplevel)"
spec="${1:-http://localhost:8080/v3/api-docs}"
output="$repo_dir/frontend/centralita/Generated/Api"
generator_image="openapitools/openapi-generator-cli:v7.14.0"

mkdir -p "$output"
docker run --rm --network host \
  -v "$repo_dir:/local" \
  "$generator_image" generate \
  -i "$spec" -g csharp \
  -o /local/frontend/centralita/Generated/Api \
  --additional-properties=targetFramework=net10.0,nullableReferenceTypes=true,packageName=GesSec.ApiClient

echo "Cliente generado en $output"
