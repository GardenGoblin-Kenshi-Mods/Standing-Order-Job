#!/usr/bin/env bash
# Emit Markdown SHA-256 tables for the completed ZIP and its inner package files.
set -euo pipefail

mod_root=$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)
package_name="StandingOrderJob"
out_dir="$mod_root/out/$package_name"
dll="$out_dir/$package_name.dll"
mod="$out_dir/$package_name.mod"
meta="$out_dir/meitou.json"

if [[ ! -f "$dll" || ! -f "$mod" || ! -f "$meta" ]]; then
    printf 'Package binaries missing. Run ./tools/package.sh first.\n' >&2
    exit 1
fi

version=$(python3 -c 'import json,sys; print(json.load(open(sys.argv[1]))["version"])' "$meta")
archive_name="${package_name}-${version}.zip"
archive="$mod_root/out/$archive_name"

if [[ ! -f "$archive" ]]; then
    printf 'Release archive missing (%s). Run ./tools/archive-package.sh first.\n' "$archive" >&2
    exit 1
fi

zip_sha=$(sha256sum "$archive" | awk '{print $1}')

printf '### Package checksums (SHA-256)\n\n'
printf '#### Release archive\n\n'
printf '| File | SHA-256 |\n'
printf '| --- | --- |\n'
printf '| `%s` | `%s` |\n\n' "$archive_name" "$zip_sha"
printf '#### Extracted package contents\n\n'
printf '| File | SHA-256 |\n'
printf '| --- | --- |\n'

python3 - "$mod_root/out" "$package_name" <<'PYEOF'
import hashlib
import sys
from pathlib import Path

out_root = Path(sys.argv[1])
package_name = sys.argv[2]
pkg_dir = out_root / package_name

core_order = [
    f"{package_name}/{package_name}.dll",
    f"{package_name}/{package_name}.mod",
    f"{package_name}/meitou.json",
]
core_set = set(core_order)
all_files = sorted(
    (p.relative_to(out_root).as_posix() for p in pkg_dir.rglob("*") if p.is_file())
)
ordered = [rel for rel in core_order if (out_root / rel).is_file()]
ordered.extend(rel for rel in all_files if rel not in core_set)

for rel in ordered:
    digest = hashlib.sha256((out_root / rel).read_bytes()).hexdigest()
    print(f"| `{rel}` | `{digest}` |")
PYEOF
