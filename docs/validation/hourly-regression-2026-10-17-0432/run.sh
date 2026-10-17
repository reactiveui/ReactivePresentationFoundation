#!/usr/bin/env bash
set -euo pipefail
source /workspace/setup/activate.sh
export DOTNET_PROCESSOR_COUNT=2
cd /workspace/ReactivePresentationFoundation
raw=/workspace/ReactivePresentationFoundation/artifacts/hourly-regression-v12
test "$(date -u +%s)" -ge "$(date -u -d '2026-10-17 04:13:23 UTC' +%s)"
test ! -e "$raw/head-before.txt"
mkdir -p "$raw/logs" "$raw/pinned" "$raw/results"
git rev-parse HEAD > "$raw/head-before.txt"
find src tests samples native -type f \( -name '*.cs' -o -name '*.rs' \) -not -path '*/obj/*' -not -path '*/bin/*' -not -path '*/target/*' -print0 | sort -z | xargs -0 sha256sum > "$raw/sources-before.sha256"
find src build -type f \( -name '*.csproj' -o -name '*.props' -o -name '*.targets' \) -not -path '*/obj/*' -not -path '*/bin/*' -print0 | sort -z | xargs -0 sha256sum > "$raw/inputs-before.sha256"
sha256sum Directory.Build.props Directory.Build.targets Directory.Packages.props >> "$raw/inputs-before.sha256"
for project in src/RPF.WindowsBase.Facade/RPF.WindowsBase.Facade.csproj src/RPF.PresentationFramework/RPF.PresentationFramework.csproj src/RPF.Wpf.Skia/RPF.Wpf.Skia.csproj src/RPF.Platform.Rust/RPF.Platform.Rust.csproj tests/RPF.Core.Tests/RPF.Core.Tests.csproj tests/RPF.WindowsBase.Tests/RPF.WindowsBase.Tests.csproj tests/RPF.Presentation.Tests/RPF.Presentation.Tests.csproj tests/RPF.Wpf.Skia.Tests/RPF.Wpf.Skia.Tests.csproj tests/RPF.Rendering.Skia.Tests/RPF.Rendering.Skia.Tests.csproj tests/RPF.Media.Tests/RPF.Media.Tests.csproj samples/ValueSerializer.Direct/ValueSerializer.Direct.csproj samples/DateTimeSerialization/DateTimeSerialization.csproj; do
  name=$(basename "$project" .csproj)
  dotnet build "$project" -c Release -f net10.0 -p:TargetFramework=net10.0 -p:BuildProjectReferences=false -m:1 -p:UseSharedCompilation=false --disable-build-servers > "$raw/logs/$name-build.log" 2>&1
done
sha256sum -c "$raw/sources-before.sha256" > "$raw/sources-after-build-check.txt"
sha256sum -c "$raw/inputs-before.sha256" > "$raw/inputs-after-build-check.txt"
entries=(RPF.Core.Tests RPF.WindowsBase.Tests RPF.Presentation.Tests RPF.Wpf.Skia.Tests RPF.Rendering.Skia.Tests RPF.Media.Tests ValueSerializer.Direct DateTimeSerialization)
for entry in "${entries[@]}"; do
  parent=tests
  [[ "$entry" == ValueSerializer.Direct || "$entry" == DateTimeSerialization ]] && parent=samples
  cp -a "$parent/$entry/bin/Release/net10.0" "$raw/pinned/$entry"
done
: > "$raw/producer-copy-sha256.txt"
for mapping in RPF.Core:RPF.Core RPF.System.Xaml:System.Xaml RPF.WindowsBase:RPF.WindowsBase RPF.WindowsBase.Facade:WindowsBase RPF.PresentationCore:PresentationCore RPF.PresentationFramework:PresentationFramework RPF.Rendering:RPF.Rendering RPF.Rendering.Skia:RPF.Rendering.Skia RPF.Wpf.Skia:RPF.Wpf.Skia; do
  project=${mapping%%:*}; assembly=${mapping#*:}
  for entry in "${entries[@]}"; do
    for extension in dll pdb; do
      copied="$raw/pinned/$entry/$assembly.$extension"
      if [[ -f "$copied" ]]; then
        producer="src/$project/bin/Release/net10.0/$assembly.$extension"
        cmp "$producer" "$copied"
        sha256sum "$producer" "$copied" >> "$raw/producer-copy-sha256.txt"
      fi
    done
  done
done
: > "$raw/extensions-deps-check.txt"
for entry in "${entries[@]}"; do
  if [[ -f "$raw/pinned/$entry/System.Xaml.dll" ]]; then
    cmp src/RPF.System.Xaml/bin/Release/net10.0/System.Windows.Extensions.dll "$raw/pinned/$entry/System.Windows.Extensions.dll"
    jq -e '[.targets|to_entries[].value|to_entries[]|.value.runtime? // {}|keys[]|select(endswith("System.Windows.Extensions.dll"))]|length==1' "$raw/pinned/$entry/$entry.deps.json" >> "$raw/extensions-deps-check.txt"
  fi
done
find "$raw/pinned" -type f -print0 | sort -z | xargs -0 sha256sum > "$raw/pinned-before.sha256"
test "$(git rev-parse HEAD)" = "$(cat "$raw/head-before.txt")"
: > "$raw/times.tsv"
overall=0
for entry in "${entries[@]}"; do
  start=$(date -u +%Y-%m-%dT%H:%M:%S.%NZ)
  set +e
  if [[ "$entry" == *.Tests ]]; then
    dotnet "$raw/pinned/$entry/$entry.dll" --report-trx --results-directory "$raw/results/$entry" > "$raw/logs/$entry-run.log" 2>&1
  else
    dotnet "$raw/pinned/$entry/$entry.dll" > "$raw/logs/$entry-run.log" 2>&1
  fi
  result=$?
  set -e
  end=$(date -u +%Y-%m-%dT%H:%M:%S.%NZ)
  printf '%s\t%s\t%s\t%s\n' "$entry" "$result" "$start" "$end" >> "$raw/times.tsv"
  [[ "$result" -eq 0 ]] || overall=1
done
sha256sum -c "$raw/pinned-before.sha256" > "$raw/pinned-after-check.txt"
sha256sum -c "$raw/sources-before.sha256" > "$raw/sources-after-run-check.txt"
sha256sum -c "$raw/inputs-before.sha256" > "$raw/inputs-after-run-check.txt"
git rev-parse HEAD > "$raw/head-after.txt"
cmp "$raw/head-before.txt" "$raw/head-after.txt"
cat "$raw/times.tsv"
exit "$overall"
