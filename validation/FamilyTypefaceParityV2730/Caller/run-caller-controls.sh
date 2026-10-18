#!/usr/bin/env bash
# Root-owned execution only; the source preparer did not execute this script.
set -euo pipefail
dotnet_path=${1:?Pass absolute dotnet path}
host_dll=${2:?Pass absolute root-built CallerHost.dll}
frozen_caller=${3:?Pass absolute frozen FamilyTypefaceOfficialCallerV2681.dll}
actor_directory=${4:?Pass actual eight-actor candidate directory}
output_directory=${5:?Pass NEW private output directory}
test ! -e "$output_directory"
mkdir -p "$output_directory"
output_directory=$(cd "$output_directory" && pwd -P)
"$dotnet_path" "$host_dll" "$frozen_caller" "$actor_directory" "$output_directory/positive.json" > "$output_directory/positive.log" 2>&1
test -s "$output_directory/positive.json" || { echo 'ERROR: missing positive caller receipt' >&2; exit 1; }
for expected_line in '  "passed": true,' '  "result": 158,' '  "expectedChecks": 158,' '  "guardOnly": false,' '  "dispatchExecuted": true,'; do
  rg -F -x -q -- "$expected_line" "$output_directory/positive.json" || { echo "ERROR: unexpected positive caller receipt: $expected_line" >&2; exit 1; }
done
run_negative() {
  local label=$1 host=$2 caller=$3 expected=${4:?Pass exact expected diagnostic}
  if "$dotnet_path" "$host" "$caller" "$actor_directory" "$output_directory/$label.json" > "$output_directory/$label.log" 2>&1; then
    echo "ERROR: caller guard accepted $label" >&2; exit 1
  fi
  if test -e "$output_directory/$label.json"; then
    echo "ERROR: caller guard wrote a receipt for $label" >&2; exit 1
  fi
  if ! rg -F -x -q -- "Unhandled exception. $expected" "$output_directory/$label.log"; then
    echo "ERROR: unexpected caller guard failure for $label; inspect $output_directory/$label.log" >&2; exit 1
  fi
}
mkdir "$output_directory/wrong-name" "$output_directory/altered-caller"
cp "$frozen_caller" "$output_directory/wrong-name/Unexpected.dll"
cp "$frozen_caller" "$output_directory/altered-caller/FamilyTypefaceOfficialCallerV2681.dll"
chmod u+w "$output_directory/altered-caller/FamilyTypefaceOfficialCallerV2681.dll"
printf x >> "$output_directory/altered-caller/FamilyTypefaceOfficialCallerV2681.dll"
run_negative wrong-name "$host_dll" "$output_directory/wrong-name/Unexpected.dll" 'System.IO.InvalidDataException: Unexpected frozen caller filename.'
run_negative altered-caller "$host_dll" "$output_directory/altered-caller/FamilyTypefaceOfficialCallerV2681.dll" "System.IO.InvalidDataException: Frozen caller SHA256 differs from root's independent pin."
for label in missing-caller-pin changed-caller-pin duplicate-caller-pin changed-actor-pin; do
  mkdir "$output_directory/$label"
  cp -a "$(dirname "$host_dll")/." "$output_directory/$label/"
done
for label in changed-caller-pin duplicate-caller-pin; do
  chmod u+w "$output_directory/$label/EXPECTED-CALLER-SHA256SUMS"
done
chmod u+w "$output_directory/changed-actor-pin/EXPECTED-ACTOR-SHA256SUMS"
rm "$output_directory/missing-caller-pin/EXPECTED-CALLER-SHA256SUMS"
printf '%064d  FamilyTypefaceOfficialCallerV2681.dll\n' 0 > "$output_directory/changed-caller-pin/EXPECTED-CALLER-SHA256SUMS"
cat "$(dirname "$host_dll")/EXPECTED-CALLER-SHA256SUMS" >> "$output_directory/duplicate-caller-pin/EXPECTED-CALLER-SHA256SUMS"
printf x >> "$output_directory/changed-actor-pin/EXPECTED-ACTOR-SHA256SUMS"
run_negative missing-caller-pin "$output_directory/missing-caller-pin/CallerHost.dll" "$frozen_caller" "System.IO.FileNotFoundException: Could not find file '$output_directory/missing-caller-pin/EXPECTED-CALLER-SHA256SUMS'."
run_negative changed-caller-pin "$output_directory/changed-caller-pin/CallerHost.dll" "$frozen_caller" "System.IO.InvalidDataException: Frozen caller SHA256 differs from root's independent pin."
run_negative duplicate-caller-pin "$output_directory/duplicate-caller-pin/CallerHost.dll" "$frozen_caller" 'System.IO.InvalidDataException: Expected exactly one caller pin.'
run_negative changed-actor-pin "$output_directory/changed-actor-pin/CallerHost.dll" "$frozen_caller" 'System.IO.InvalidDataException: Actor manifest differs from root-sealed new-cohort pins.'
echo 'PASS six copied negative caller/expected-manifest controls.'
