#!/usr/bin/env bash
# derleme ve temel dosya kontrolleri; veritabanini degistirmez
set -euo pipefail
cd "$(dirname "$0")/.."
echo '--- Temel dosyalar ---'
for file in Views/Account/Login.cshtml Views/Account/Register.cshtml Views/Shared/_DashboardLayout.cshtml Views/Shared/_ListToolbar.cshtml Views/Shared/_RowActions.cshtml Mcp/PatiTakipTools.cs; do
  test -s "$file" || { echo "Eksik: $file"; exit 1; }
done
if command -v node >/dev/null 2>&1; then
  node --check wwwroot/js/patitakip-dashboard.js
  for file in wwwroot/js/*.js; do node --check "$file"; done
fi
echo '--- .NET restore ve build ---'
dotnet restore
dotnet build
echo '--- Migration listesi ---'
if dotnet ef --version >/dev/null 2>&1; then dotnet ef migrations list --context AppDbContext; fi
echo 'Kontroller bitti. Giris, yetkiler ve MCP manuel olarak test edilmelidir.'
