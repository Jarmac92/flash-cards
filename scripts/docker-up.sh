#!/usr/bin/env bash
set -euo pipefail

cd "$(dirname "$0")/.."

export APP_VERSION="$(tr -d '\r\n' < VERSION)"

docker compose up -d --build
