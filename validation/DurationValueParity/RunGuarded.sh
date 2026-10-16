#!/usr/bin/env bash
set -euo pipefail
repository="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
cd "$repository"
source /workspace/setup/activate.sh
export DOTNET_PROCESSOR_COUNT=2
export DURATION_VALUE_ACTOR_ROOT="${1:?released root actor directory required}"
export DURATION_VALUE_RECORDS="${2:-$repository/validation/DurationValueParity/records}"
mkdir -p "$DURATION_VALUE_RECORDS"
fixture="$repository/validation/DurationValueParity"
sha256sum --check "$fixture/records/frozen-source.sha256"
sha256sum --check "$fixture/records/genuine-caller.sha256"
dotnet build "$fixture/Metadata/Metadata.csproj" -c Release > "$DURATION_VALUE_RECORDS/metadata-build.txt" 2>&1
dotnet build "$fixture/Prelaunch/Prelaunch.csproj" -c Release > "$DURATION_VALUE_RECORDS/prelaunch-build.txt" 2>&1
dotnet build "$fixture/FocusedTests/FocusedTests.csproj" -c Release -p:ProductRoot="$DURATION_VALUE_ACTOR_ROOT" > "$DURATION_VALUE_RECORDS/focused-build.txt" 2>&1
dotnet "$fixture/Metadata/bin/Release/net10.0/Metadata.dll" "$DURATION_VALUE_ACTOR_ROOT/PresentationCore.dll" > "$DURATION_VALUE_RECORDS/actor-metadata.json"
dotnet "$fixture/Metadata/bin/Release/net10.0/Metadata.dll" compare "$fixture/records/reference-metadata.json" "$DURATION_VALUE_RECORDS/actor-metadata.json" > "$DURATION_VALUE_RECORDS/actor-contract-receipt.json"
dotnet "$fixture/Prelaunch/bin/Release/net10.0/Prelaunch.dll" "$DURATION_VALUE_ACTOR_ROOT" "$fixture/FocusedTests/bin/Release/net10.0" "$fixture/Genuine/bin/Release/net10.0/DurationValueParity.Genuine.dll" "$DURATION_VALUE_RECORDS/prelaunch-manifest.json" > "$DURATION_VALUE_RECORDS/prelaunch.txt"
dotnet "$fixture/FocusedTests/bin/Release/net10.0/FocusedTests.dll" --results-directory "$DURATION_VALUE_RECORDS/plain" > "$DURATION_VALUE_RECORDS/plain-tests.txt" 2>&1
dotnet "$fixture/Prelaunch/bin/Release/net10.0/Prelaunch.dll" verify "$DURATION_VALUE_RECORDS/prelaunch-manifest.json" > "$DURATION_VALUE_RECORDS/post-plain-restoration.txt"
dotnet "$fixture/FocusedTests/bin/Release/net10.0/FocusedTests.dll" --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml --results-directory "$DURATION_VALUE_RECORDS/actor" > "$DURATION_VALUE_RECORDS/actor-tests.txt" 2>&1
dotnet "$fixture/Prelaunch/bin/Release/net10.0/Prelaunch.dll" verify "$DURATION_VALUE_RECORDS/prelaunch-manifest.json" > "$DURATION_VALUE_RECORDS/post-coverage-restoration.txt"
sha256sum --check "$fixture/records/frozen-source.sha256" > "$DURATION_VALUE_RECORDS/postlaunch-source.txt"
sha256sum --check "$fixture/records/genuine-caller.sha256" >> "$DURATION_VALUE_RECORDS/postlaunch-source.txt"
dotnet run --project validation/ChangedCodeCoverage -c Release -- --source-root "$repository" --report "$DURATION_VALUE_RECORDS/actor/coverage.cobertura.xml" --receipt "$DURATION_VALUE_RECORDS/whole-files-coverage-receipt.json" --manifest "$fixture/records/coverage-selection.json" > "$DURATION_VALUE_RECORDS/coverage-gate.txt" 2>&1
cat "$DURATION_VALUE_RECORDS/actor-contract-receipt.json" "$DURATION_VALUE_RECORDS/plain-tests.txt" "$DURATION_VALUE_RECORDS/actor-tests.txt" "$DURATION_VALUE_RECORDS/post-coverage-restoration.txt" "$DURATION_VALUE_RECORDS/coverage-gate.txt"
