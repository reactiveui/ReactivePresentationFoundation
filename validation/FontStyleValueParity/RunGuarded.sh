#!/usr/bin/env bash
set -euo pipefail
repository="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
cd "$repository"
source /workspace/setup/activate.sh
export DOTNET_PROCESSOR_COUNT=2
export FONT_STYLE_ACTOR_ROOT="${1:?released actor directory required}"
export FONT_STYLE_RECORDS="$repository/validation/FontStyleValueParity/records"
sha256sum --check "$FONT_STYLE_RECORDS/frozen-source.sha256"
sha256sum --check "$FONT_STYLE_RECORDS/frozen-caller.sha256"
dotnet build validation/FontStyleValueParity/FocusedTests/FocusedTests.csproj -c Release -p:ProductRoot="$FONT_STYLE_ACTOR_ROOT" > "$FONT_STYLE_RECORDS/focused-build.txt" 2>&1
dotnet build validation/FontStyleValueParity/Prelaunch/Prelaunch.csproj -c Release > "$FONT_STYLE_RECORDS/prelaunch-build.txt" 2>&1
dotnet validation/FontStyleValueParity/Prelaunch/bin/Release/net10.0/Prelaunch.dll "$FONT_STYLE_ACTOR_ROOT" "$repository/validation/FontStyleValueParity/FocusedTests/bin/Release/net10.0" "$repository/validation/FontStyleValueParity/Genuine/bin/Release/net10.0/FontStyleValueParity.Genuine.dll" "$FONT_STYLE_RECORDS/prelaunch-manifest.json" > "$FONT_STYLE_RECORDS/prelaunch.txt"
sha256sum "$FONT_STYLE_ACTOR_ROOT/PresentationCore.dll" "$FONT_STYLE_ACTOR_ROOT/PresentationCore.pdb" validation/FontStyleValueParity/FocusedTests/bin/Release/net10.0/PresentationCore.dll validation/FontStyleValueParity/FocusedTests/bin/Release/net10.0/PresentationCore.pdb validation/FontStyleValueParity/FocusedTests/bin/Release/net10.0/FontStyleValueParity.Genuine.dll > "$FONT_STYLE_RECORDS/prelaunch-inputs.sha256"
dotnet validation/FontStyleValueParity/Metadata/bin/Release/net10.0/Metadata.dll "$FONT_STYLE_ACTOR_ROOT/PresentationCore.dll" > "$FONT_STYLE_RECORDS/actor-metadata.json"
dotnet validation/FontStyleValueParity/Compare/bin/Release/net10.0/Compare.dll "$FONT_STYLE_RECORDS/reference-metadata.json" "$FONT_STYLE_RECORDS/actor-metadata.json" "$FONT_STYLE_RECORDS/actor-contract-receipt.json" > "$FONT_STYLE_RECORDS/actor-compare.txt" 2>&1
dotnet validation/FontStyleValueParity/FocusedTests/bin/Release/net10.0/FocusedTests.dll --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml --results-directory "$FONT_STYLE_RECORDS/actor" > "$FONT_STYLE_RECORDS/actor-tests.txt" 2>&1
dotnet validation/FontStyleValueParity/Prelaunch/bin/Release/net10.0/Prelaunch.dll --verify "$FONT_STYLE_RECORDS/prelaunch-manifest.json" > "$FONT_STYLE_RECORDS/postlaunch-manifest.txt"
sha256sum --check "$FONT_STYLE_RECORDS/prelaunch-inputs.sha256" > "$FONT_STYLE_RECORDS/postlaunch-inputs.txt"
sha256sum --check "$FONT_STYLE_RECORDS/frozen-source.sha256" >> "$FONT_STYLE_RECORDS/postlaunch-inputs.txt"
sha256sum --check "$FONT_STYLE_RECORDS/frozen-caller.sha256" >> "$FONT_STYLE_RECORDS/postlaunch-inputs.txt"
dotnet run --project validation/ChangedCodeCoverage -c Release -- --source-root "$repository" --report "$FONT_STYLE_RECORDS/actor/coverage.cobertura.xml" --receipt "$FONT_STYLE_RECORDS/whole-files-coverage-receipt.json" --file src/RPF.PresentationCore/FontStyle.cs --file src/RPF.PresentationCore/FontStyles.cs > "$FONT_STYLE_RECORDS/coverage-gate.txt" 2>&1
cat "$FONT_STYLE_RECORDS/actor-tests.txt" "$FONT_STYLE_RECORDS/coverage-gate.txt"
