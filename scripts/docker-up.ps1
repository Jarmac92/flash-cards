$ErrorActionPreference = "Stop"

Set-Location (Join-Path $PSScriptRoot "..")

$env:APP_VERSION = (Get-Content VERSION -Raw).Trim()

docker compose up -d --build

if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}
