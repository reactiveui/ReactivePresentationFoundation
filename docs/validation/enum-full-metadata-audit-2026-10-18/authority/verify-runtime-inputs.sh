#!/usr/bin/env bash
set -euo pipefail
package=/tmp/genuine-wpf-runtime-v2169/official-runtime.nupkg
expected_package=af044758d6bc23eca96b60c9ce13b38f211c3e736eef9458de3cadbbd3e20ff2
actual_package=$(sha256sum "$package")
test "${actual_package%% *}" = "$expected_package"
count=0
while IFS=$'\t' read -r role owner expected path; do
  test "$role" = primary || continue
  actual_file=$(sha256sum "$path")
  test "${actual_file%% *}" = "$expected"
  actual_entry=$(unzip -p "$package" "runtimes/win-x64/lib/net10.0/$owner.dll" | sha256sum)
  test "${actual_entry%% *}" = "$expected"
  count=$((count + 1))
done < /workspace/scratch/enum-full-metadata-plan-v3497/inputs/runtime.tsv
test "$count" -eq 17
printf 'Verified %s runtime owners against the hash-pinned 10.0.13 official package.\n' "$count"
