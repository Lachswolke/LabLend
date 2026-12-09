#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
dal=Backend/LabLend2.DAL
api=Backend/LabLend2.Api
dotnet tool restore
dotnet restore Backend/Backend.slnx
ef() { dotnet ef "$@" --project "$dal" --startup-project "$api"; }
if ! compgen -G "$dal/Migrations/*_Initial.cs" >/dev/null; then
  ef migrations add Initial --output-dir Migrations
fi
# EF generates all table, index, seed and snapshot code. Only SQL objects need custom migration code.
python3 - <<'PY'
from pathlib import Path
import re
files=list(Path('Backend/LabLend2.DAL/Migrations').glob('*_Initial.cs'))
assert len(files)==1, 'Expected exactly one Initial migration'
p=files[0]; s=p.read_text(encoding='utf-8-sig')
if 'DatabaseObjects.Up(migrationBuilder)' not in s:
    s,n=re.subn(r'(\n\s*}\s*\n\s*/// <inheritdoc />\s*\n\s*protected override void Down)',r'\n            LabLend2.DAL.Data.DatabaseObjects.Up(migrationBuilder);\1',s,count=1)
    if n!=1: raise RuntimeError('Cannot locate Up/Down boundary')
    s,n=re.subn(r'(protected override void Down\(MigrationBuilder migrationBuilder\)\s*\{)',r'\1\n            LabLend2.DAL.Data.DatabaseObjects.Down(migrationBuilder);',s,count=1)
    if n!=1: raise RuntimeError('Cannot locate Down method')
    p.write_text(s,encoding='utf-8')
PY
ef migrations script --output "$PWD/initial.sql"
ef database update
