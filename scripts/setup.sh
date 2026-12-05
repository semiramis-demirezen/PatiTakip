#!/usr/bin/env bash
# patitakip kontrol betigi veri tabanini otomatik degistirmez
set -euo pipefail
cd "$(dirname "$0")/.."
command -v dotnet >/dev/null || { echo '.NET 10 SDK gerekli'; exit 1; }
dotnet restore
dotnet build
echo 'Migration listesini kontrol edin:'
if dotnet ef --version >/dev/null 2>&1; then
  dotnet ef migrations list --context AppDbContext
else
  echo 'dotnet ef kurulu degil: dotnet tool install --global dotnet-ef'
fi
echo 'Sonraki adimlar: KURULUM_VE_TEST.md'
