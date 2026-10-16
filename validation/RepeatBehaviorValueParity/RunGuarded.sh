#!/usr/bin/env bash
set -euo pipefail
repository="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
cd "$repository"
source /workspace/setup/activate.sh
export DOTNET_PROCESSOR_COUNT=2
export REPEAT_BEHAVIOR_ACTOR_ROOT="${1:?released actor directory required}"
export REPEAT_BEHAVIOR_RECORDS="$repository/validation/RepeatBehaviorValueParity/records"
sha256sum --check "$REPEAT_BEHAVIOR_RECORDS/frozen-source.sha256"
sha256sum --check "$REPEAT_BEHAVIOR_RECORDS/frozen-caller.sha256"
dotnet build validation/RepeatBehaviorValueParity/Metadata/Metadata.csproj -c Release > "$REPEAT_BEHAVIOR_RECORDS/metadata-build.txt" 2>&1
dotnet build validation/RepeatBehaviorValueParity/Compare/Compare.csproj -c Release > "$REPEAT_BEHAVIOR_RECORDS/compare-build.txt" 2>&1
dotnet build validation/RepeatBehaviorValueParity/FocusedTests/FocusedTests.csproj -c Release -p:ProductRoot="$REPEAT_BEHAVIOR_ACTOR_ROOT" > "$REPEAT_BEHAVIOR_RECORDS/focused-build.txt" 2>&1
dotnet build validation/RepeatBehaviorValueParity/Prelaunch/Prelaunch.csproj -c Release > "$REPEAT_BEHAVIOR_RECORDS/prelaunch-build.txt" 2>&1
dotnet validation/RepeatBehaviorValueParity/Prelaunch/bin/Release/net10.0/Prelaunch.dll "$REPEAT_BEHAVIOR_ACTOR_ROOT" "$repository/validation/RepeatBehaviorValueParity/FocusedTests/bin/Release/net10.0" "$repository/validation/RepeatBehaviorValueParity/Genuine/bin/Release/net10.0/RepeatBehaviorValueParity.Genuine.dll" "$REPEAT_BEHAVIOR_RECORDS/prelaunch-manifest.json" > "$REPEAT_BEHAVIOR_RECORDS/prelaunch.txt"
sha256sum "$REPEAT_BEHAVIOR_ACTOR_ROOT/PresentationCore.dll" "$REPEAT_BEHAVIOR_ACTOR_ROOT/PresentationCore.pdb" validation/RepeatBehaviorValueParity/FocusedTests/bin/Release/net10.0/PresentationCore.dll validation/RepeatBehaviorValueParity/FocusedTests/bin/Release/net10.0/PresentationCore.pdb validation/RepeatBehaviorValueParity/FocusedTests/bin/Release/net10.0/RepeatBehaviorValueParity.Genuine.dll > "$REPEAT_BEHAVIOR_RECORDS/prelaunch-inputs.sha256"
dotnet validation/RepeatBehaviorValueParity/Metadata/bin/Release/net10.0/Metadata.dll "$REPEAT_BEHAVIOR_ACTOR_ROOT/PresentationCore.dll" > "$REPEAT_BEHAVIOR_RECORDS/actor-metadata.json"
dotnet validation/RepeatBehaviorValueParity/Compare/bin/Release/net10.0/Compare.dll "$REPEAT_BEHAVIOR_RECORDS/canonical-metadata.json" "$REPEAT_BEHAVIOR_RECORDS/actor-metadata.json" "$REPEAT_BEHAVIOR_RECORDS/actor-contract-receipt.json" > "$REPEAT_BEHAVIOR_RECORDS/actor-compare.txt" 2>&1
dotnet validation/RepeatBehaviorValueParity/FocusedTests/bin/Release/net10.0/FocusedTests.dll --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml --results-directory "$REPEAT_BEHAVIOR_RECORDS/actor" > "$REPEAT_BEHAVIOR_RECORDS/actor-tests.txt" 2>&1
dotnet validation/RepeatBehaviorValueParity/Prelaunch/bin/Release/net10.0/Prelaunch.dll --verify "$REPEAT_BEHAVIOR_RECORDS/prelaunch-manifest.json" > "$REPEAT_BEHAVIOR_RECORDS/postlaunch-manifest.txt"
sha256sum --check "$REPEAT_BEHAVIOR_RECORDS/prelaunch-inputs.sha256" > "$REPEAT_BEHAVIOR_RECORDS/postlaunch-inputs.txt"
sha256sum --check "$REPEAT_BEHAVIOR_RECORDS/frozen-source.sha256" >> "$REPEAT_BEHAVIOR_RECORDS/postlaunch-inputs.txt"
sha256sum --check "$REPEAT_BEHAVIOR_RECORDS/frozen-caller.sha256" >> "$REPEAT_BEHAVIOR_RECORDS/postlaunch-inputs.txt"
dotnet run --project validation/ChangedCodeCoverage -c Release -- --source-root "$repository" --report "$REPEAT_BEHAVIOR_RECORDS/actor/coverage.cobertura.xml" --receipt "$REPEAT_BEHAVIOR_RECORDS/whole-files-coverage-receipt.json" --file src/RPF.PresentationCore/Animation/RepeatBehavior.cs --file src/RPF.PresentationCore/Animation/RepeatBehaviorConverter.cs > "$REPEAT_BEHAVIOR_RECORDS/coverage-gate.txt" 2>&1
cat "$REPEAT_BEHAVIOR_RECORDS/actor-tests.txt" "$REPEAT_BEHAVIOR_RECORDS/coverage-gate.txt"
