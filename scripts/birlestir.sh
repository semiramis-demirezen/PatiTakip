#!/usr/bin/env bash
# mevcut github projesini koruyarak birlestiriyoruz
set -euo pipefail
SOURCE="$(cd "$(dirname "$0")/.." && pwd)"
TARGET="${1:-/workspaces/PatiTakip}"
if [ ! -d "$TARGET" ] || [ ! -f "$TARGET/PatiTakip.csproj" ]; then
    echo 'Hedef bir PatiTakip projesi degil:' "$TARGET"; exit 1
fi
if [ "$SOURCE" = "$(cd "$TARGET" && pwd)" ]; then
    echo 'Kaynak ile hedef ayni klasor olamaz'; exit 1
fi
STAMP="$(date +%Y%m%d_%H%M%S)"
BACKUP="${TARGET%/}_yedek_${STAMP}"
cp -a "$TARGET" "$BACKUP"
echo "Mevcut projenin yedegi: $BACKUP"
python3 - "$SOURCE" "$TARGET" <<'PYCODE'
from pathlib import Path
import shutil,sys
src,dst=(Path(x).resolve() for x in sys.argv[1:])
for p in src.rglob('*'):
    rel=p.relative_to(src)
    if not rel.parts or any(x in {'.git','Migrations','bin','obj','.vs','.vscode','.env'} for x in rel.parts):continue
    if p.name in {'appsettings.Development.json','appsettings.Local.json'} or p.suffix in {'.db','.bak','.zip'}:continue
    target=dst/rel
    if p.is_dir():target.mkdir(parents=True,exist_ok=True)
    elif p.is_file():target.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(p,target)
print('Kaynaklar kopyalandi. Migrations, .git ve yerel veritabani korundu.')
PYCODE
echo 'Devam: cd' "$TARGET" '&& dotnet restore && dotnet build'
