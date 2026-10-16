#!/usr/bin/env bash
set -euo pipefail
repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
cd "$repo_root"
export DOTNET_ROOT=/workspace/toolchains/dotnet
export NUGET_PACKAGES=/workspace/toolchains/nuget
export DOTNET_PROCESSOR_COUNT=2
records="$repo_root/validation/FontStyleConverter/records"
actor="$repo_root/artifacts/font-converters-composed-v6/actor"
test_bin="$repo_root/validation/FontStyleConverter/FocusedTests/bin/Release/net10.0"
caller="$repo_root/validation/FontStyleConverter/Genuine/bin/Release/net10.0/FontStyleConverter.Genuine.dll"
export FONT_STYLE_PRELAUNCH_MANIFEST="$records/guarded-prelaunch.json"
"$DOTNET_ROOT/dotnet" build validation/FontStyleConverter/Prelaunch/Prelaunch.csproj -c Release > "$records/prelaunch-build.txt" 2>&1
"$DOTNET_ROOT/dotnet" build validation/FontStyleConverter/FocusedTests/FocusedTests.csproj -c Release > "$records/focused-build-guarded.txt" 2>&1
sha256sum --check "$records/frozen-source.sha256" > "$records/guarded-source-before.txt"
sha256sum --check "$records/frozen-caller.sha256" > "$records/guarded-caller-before.txt"
cmp "$actor/PresentationCore.dll" "$test_bin/PresentationCore.dll"
cmp "$actor/PresentationCore.pdb" "$test_bin/PresentationCore.pdb"
cmp "$caller" "$test_bin/FontStyleConverter.Genuine.dll"
"$DOTNET_ROOT/dotnet" validation/FontStyleConverter/Prelaunch/bin/Release/net10.0/Prelaunch.dll "$repo_root" "$FONT_STYLE_PRELAUNCH_MANIFEST" > "$records/guarded-prelaunch.txt"
"$DOTNET_ROOT/dotnet" "$test_bin/FocusedTests.dll" --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml --results-directory "$repo_root/artifacts/font-converters-composed-v6/font-style-guarded" > "$records/guarded-focused-tests.txt" 2>&1
"$DOTNET_ROOT/dotnet" validation/FontStyleConverter/Prelaunch/bin/Release/net10.0/Prelaunch.dll --verify "$FONT_STYLE_PRELAUNCH_MANIFEST" > "$records/guarded-postlaunch.txt"
cmp "$actor/PresentationCore.dll" "$test_bin/PresentationCore.dll"
cmp "$actor/PresentationCore.pdb" "$test_bin/PresentationCore.pdb"
cmp "$caller" "$test_bin/FontStyleConverter.Genuine.dll"
sha256sum --check "$records/frozen-source.sha256" > "$records/guarded-source-after.txt"
sha256sum --check "$records/frozen-caller.sha256" > "$records/guarded-caller-after.txt"
"$DOTNET_ROOT/dotnet" validation/ChangedCodeCoverage/bin/Release/net11.0/ChangedCodeCoverage.dll --source-root "$repo_root" --report artifacts/font-converters-composed-v6/font-style-guarded/coverage.cobertura.xml --receipt "$records/guarded-changed-coverage.json" --manifest "$records/changed-lines.json" > "$records/guarded-coverage-gate.txt"
gzip -c artifacts/font-converters-composed-v6/font-style-guarded/coverage.cobertura.xml > "$records/guarded-coverage.cobertura.xml.gz"
cp artifacts/font-converters-composed-v6/font-style-guarded/FocusedTests-linux-net10.0.tunit-report.json "$records/guarded-FocusedTests-linux-net10.0.tunit-report.json"
cat "$records/guarded-focused-tests.txt" "$records/guarded-coverage-gate.txt" "$records/guarded-postlaunch.txt"
