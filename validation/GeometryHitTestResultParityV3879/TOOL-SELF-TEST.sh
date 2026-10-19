#!/usr/bin/env bash
set -euo pipefail

if [[ $# -ne 5 ]]; then
  echo "Usage: TOOL-SELF-TEST.sh <reference.dll> <runtime.dll> <before.dll> <candidate.dll> <evidence-directory>" >&2
  exit 2
fi

ROOT="$(git rev-parse --show-toplevel)"
REFERENCE="$(realpath "$1")"
RUNTIME="$(realpath "$2")"
BEFORE="$(realpath "$3")"
CANDIDATE="$(realpath "$4")"
EVIDENCE="$(realpath -m "$5")"
INSPECTOR="$ROOT/validation/GeometryHitTestResultParityV3879/MetadataInspector/bin/Release/net10.0/GeometryHitTestResultMetadataInspector.dll"
DELIVERY="$ROOT/validation/GeometryHitTestResultParityV3879/DeliveryGate/bin/Release/net10.0/GeometryHitTestResultDeliveryGate.dll"
PRODUCT_SELECTOR="$ROOT/validation/GeometryHitTestResultParityV3879/changed-lines.json"
TOOLS_SELECTOR="$ROOT/validation/GeometryHitTestResultParityV3879/changed-lines-inspector.json"
WORK="$(mktemp -d)"
COUNT=0
PASSED=0

cleanup() {
  chmod -R u+w "$WORK" 2>/dev/null || true
  find "$WORK" -depth -delete
}
trap cleanup EXIT
mkdir -p "$EVIDENCE"

run_pass() {
  COUNT=$((COUNT + 1))
  "$@" >"$WORK/stdout-$COUNT.txt" 2>"$WORK/stderr-$COUNT.txt"
  PASSED=$((PASSED + 1))
}

run_reject() {
  COUNT=$((COUNT + 1))
  if "$@" >"$WORK/stdout-$COUNT.txt" 2>"$WORK/stderr-$COUNT.txt"; then
    echo "Expected rejection: $*" >&2
    exit 1
  fi
  PASSED=$((PASSED + 1))
}

receipt() {
  printf '%s/receipt-%03d.json' "$WORK" "$COUNT"
}

INSPECT=(dotnet exec "$INSPECTOR")
GATE=(dotnet exec "$DELIVERY")

run_pass "${INSPECT[@]}" verify ref "$REFERENCE" "$(receipt)"
run_pass "${INSPECT[@]}" verify runtime "$RUNTIME" "$(receipt)"
run_pass "${INSPECT[@]}" verify candidate "$CANDIDATE" "$(receipt)"
run_pass "${INSPECT[@]}" compare-base "$BEFORE" "$CANDIDATE" "$(receipt)"
run_pass "${INSPECT[@]}" self-test "$REFERENCE" "$RUNTIME" "$CANDIDATE" "$EVIDENCE/metadata-self-test.json"
run_reject "${INSPECT[@]}" compare-base "$CANDIDATE" "$BEFORE" "$(receipt)"
run_reject "${INSPECT[@]}" verify invalid "$CANDIDATE" "$(receipt)"
run_reject "${INSPECT[@]}" invalid
run_reject "${INSPECT[@]}" verify
run_reject "${INSPECT[@]}" compare-base
printf 'not a managed assembly\n' >"$WORK/not-managed.dll"
run_reject "${INSPECT[@]}" verify candidate "$WORK/not-managed.dll" "$(receipt)"

run_pass "${GATE[@]}" selector "$PRODUCT_SELECTOR" "$(receipt)"
run_pass "${GATE[@]}" selector "$TOOLS_SELECTOR" "$(receipt)"
run_reject "${GATE[@]}" invalid
run_reject "${GATE[@]}" selector
run_reject "${GATE[@]}" coverage

cat >"$WORK/selector-root.json" <<'JSON'
{}
JSON
cat >"$WORK/selector-null.json" <<'JSON'
null
JSON
cat >"$WORK/selector-null-row.json" <<'JSON'
{"files":[null]}
JSON
cat >"$WORK/selector-row.json" <<'JSON'
{"files":[{"path":"src/RPF.PresentationCore/Media/GeometryHitTestResult.cs","ranges":null,"extra":true}]}
JSON
cat >"$WORK/selector-range.json" <<'JSON'
{"files":[{"path":"src/RPF.PresentationCore/Media/GeometryHitTestResult.cs","ranges":[[1,2]]}]}
JSON
cat >"$WORK/selector-missing-path.json" <<'JSON'
{"files":[{"path":null,"ranges":null}]}
JSON
cat >"$WORK/selector-wrong-profile.json" <<'JSON'
{"files":[{"path":"src/RPF.PresentationCore/HitTestResult.cs","ranges":null},{"path":"src/RPF.PresentationCore/Media/GeometryHitTestResult.cs","ranges":null}]}
JSON
run_reject "${GATE[@]}" selector "$WORK/selector-root.json" "$(receipt)"
run_reject "${GATE[@]}" selector "$WORK/selector-null.json" "$(receipt)"
run_reject "${GATE[@]}" selector "$WORK/selector-null-row.json" "$(receipt)"
run_reject "${GATE[@]}" selector "$WORK/selector-row.json" "$(receipt)"
run_reject "${GATE[@]}" selector "$WORK/selector-range.json" "$(receipt)"
run_reject "${GATE[@]}" selector "$WORK/selector-missing-path.json" "$(receipt)"
run_reject "${GATE[@]}" selector "$WORK/selector-wrong-profile.json" "$(receipt)"

make_coverage() {
  local selector="$1"
  local output="$2"
  local hits="$3"
  {
    printf '%s\n' '<?xml version="1.0"?><coverage><packages><package><classes>'
    jq -r '.files[].path' "$selector" | while IFS= read -r path; do
      printf '<class filename="/_/%s"><lines>' "$path"
      printf '<line number="1" hits="%s" branch="true" condition-coverage="100%% (2/2)"/>' "$hits"
      printf '<line number="2" hits="%s" branch="false"/>' "$hits"
      printf '</lines></class>\n'
    done
    printf '%s\n' '<class filename="unmatched.cs"><lines><line number="1" hits="0" branch="false"/></lines></class>'
    printf '%s\n' '</classes></package></packages></coverage>'
  } >"$output"
}

make_coverage "$PRODUCT_SELECTOR" "$WORK/product-pass.xml" 1
make_coverage "$TOOLS_SELECTOR" "$WORK/tools-pass.xml" 1
make_coverage "$PRODUCT_SELECTOR" "$WORK/product-fail.xml" 0
run_pass "${GATE[@]}" coverage "$PRODUCT_SELECTOR" "$WORK/product-pass.xml" "$(receipt)"
run_pass "${GATE[@]}" coverage "$TOOLS_SELECTOR" "$WORK/tools-pass.xml" "$EVIDENCE/tools-coverage-gate.json"
run_reject "${GATE[@]}" coverage "$PRODUCT_SELECTOR" "$WORK/product-fail.xml" "$(receipt)"
cat >"$WORK/product-no-branches.xml" <<'XML'
<coverage><packages><package><classes>
<class filename="src/RPF.PresentationCore/Media/GeometryHitTestResult.cs"><lines><line number="1" hits="1" branch="false"/></lines></class>
<class filename="src/RPF.PresentationCore/HitTestResult.cs"><lines><line number="1" hits="1"/></lines></class>
</classes></package></packages></coverage>
XML
cat >"$WORK/product-half-branches.xml" <<'XML'
<coverage><packages><package><classes>
<class filename="src/RPF.PresentationCore/Media/GeometryHitTestResult.cs"><lines><line number="1" hits="1" branch="true" condition-coverage="50% (1/2)"/></lines></class>
<class filename="src/RPF.PresentationCore/HitTestResult.cs"><lines><line number="1" hits="1" branch="true" condition-coverage="50% (1/2)"/></lines></class>
</classes></package></packages></coverage>
XML
cat >"$WORK/product-duplicates.xml" <<'XML'
<coverage><packages><package><classes>
<class><lines><line number="1" hits="1"/></lines></class>
<class filename="src/RPF.PresentationCore/Media/GeometryHitTestResult.cs"><lines><line number="1" hits="0" branch="false"/></lines></class>
<class filename="src/RPF.PresentationCore/Media/GeometryHitTestResult.cs"><lines><line number="1" hits="1" branch="false"/></lines></class>
<class filename="src/RPF.PresentationCore/Media/GeometryHitTestResult.cs"><lines><line number="1" hits="0" branch="false"/></lines></class>
<class filename="src/RPF.PresentationCore/HitTestResult.cs"><lines><line number="1" hits="1" branch="false"/></lines></class>
</classes></package></packages></coverage>
XML
run_pass "${GATE[@]}" coverage "$PRODUCT_SELECTOR" "$WORK/product-no-branches.xml" "$(receipt)"
run_reject "${GATE[@]}" coverage "$PRODUCT_SELECTOR" "$WORK/product-half-branches.xml" "$(receipt)"
run_pass "${GATE[@]}" coverage "$PRODUCT_SELECTOR" "$WORK/product-duplicates.xml" "$(receipt)"
cat >"$WORK/coverage-missing.xml" <<'XML'
<coverage><packages><package><classes><class filename="other.cs"><lines><line number="1" hits="1" branch="false"/></lines></class></classes></package></packages></coverage>
XML
cat >"$WORK/coverage-bad-branch.xml" <<'XML'
<coverage><packages><package><classes><class filename="src/RPF.PresentationCore/Media/GeometryHitTestResult.cs"><lines><line number="1" hits="1" branch="true"/></lines></class></classes></package></packages></coverage>
XML
cat >"$WORK/coverage-bad-open.xml" <<'XML'
<coverage><packages><package><classes><class filename="src/RPF.PresentationCore/Media/GeometryHitTestResult.cs"><lines><line number="1" hits="1" branch="true" condition-coverage="bad"/></lines></class></classes></package></packages></coverage>
XML
cat >"$WORK/coverage-bad-slash.xml" <<'XML'
<coverage><packages><package><classes><class filename="src/RPF.PresentationCore/Media/GeometryHitTestResult.cs"><lines><line number="1" hits="1" branch="true" condition-coverage="bad (1)"/></lines></class></classes></package></packages></coverage>
XML
cat >"$WORK/coverage-bad-close.xml" <<'XML'
<coverage><packages><package><classes><class filename="src/RPF.PresentationCore/Media/GeometryHitTestResult.cs"><lines><line number="1" hits="1" branch="true" condition-coverage="bad (1/2"/></lines></class></classes></package></packages></coverage>
XML
cat >"$WORK/coverage-no-number.xml" <<'XML'
<coverage><packages><package><classes><class filename="src/RPF.PresentationCore/Media/GeometryHitTestResult.cs"><lines><line hits="1" branch="false"/></lines></class></classes></package></packages></coverage>
XML
cat >"$WORK/coverage-no-hits.xml" <<'XML'
<coverage><packages><package><classes><class filename="src/RPF.PresentationCore/Media/GeometryHitTestResult.cs"><lines><line number="1" branch="false"/></lines></class><class filename="src/RPF.PresentationCore/HitTestResult.cs"><lines><line number="1" hits="1" branch="false"/></lines></class></classes></package></packages></coverage>
XML
run_reject "${GATE[@]}" coverage "$PRODUCT_SELECTOR" "$WORK/coverage-missing.xml" "$(receipt)"
run_reject "${GATE[@]}" coverage "$PRODUCT_SELECTOR" "$WORK/coverage-bad-branch.xml" "$(receipt)"
run_reject "${GATE[@]}" coverage "$PRODUCT_SELECTOR" "$WORK/coverage-bad-open.xml" "$(receipt)"
run_reject "${GATE[@]}" coverage "$PRODUCT_SELECTOR" "$WORK/coverage-bad-slash.xml" "$(receipt)"
run_reject "${GATE[@]}" coverage "$PRODUCT_SELECTOR" "$WORK/coverage-bad-close.xml" "$(receipt)"
run_reject "${GATE[@]}" coverage "$PRODUCT_SELECTOR" "$WORK/coverage-no-number.xml" "$(receipt)"
run_reject "${GATE[@]}" coverage "$PRODUCT_SELECTOR" "$WORK/coverage-no-hits.xml" "$(receipt)"

PACKAGE_ROOT="$WORK/package"
mkdir -p "$PACKAGE_ROOT/lib/net8.0" "$PACKAGE_ROOT/lib/net9.0" "$PACKAGE_ROOT/lib/net10.0" "$PACKAGE_ROOT/lib/net11.0"
for tfm in net8.0 net9.0 net10.0 net11.0; do
  printf 'assembly %s\n' "$tfm" >"$PACKAGE_ROOT/lib/$tfm/PresentationCore.dll"
done
printf 'readme\n' >"$PACKAGE_ROOT/README.md"
cat >"$PACKAGE_ROOT/RPF.PresentationCore.nuspec" <<'XML'
<?xml version="1.0"?><package><metadata><id>RPF.PresentationCore</id><version>1.2.3</version></metadata></package>
XML
(cd "$PACKAGE_ROOT" && zip -q -r "$WORK/valid.nupkg" .)
run_pass "${GATE[@]}" package "$WORK/valid.nupkg" 1.2.3 "$(receipt)"
run_reject "${GATE[@]}" package "$WORK/valid.nupkg" 9.9.9 "$(receipt)"
(cd "$PACKAGE_ROOT" && zip -q -r "$WORK/missing-framework.nupkg" . -x 'lib/net11.0/*')
(cd "$PACKAGE_ROOT" && zip -q -r "$WORK/missing-readme.nupkg" . -x 'README.md')
(cd "$PACKAGE_ROOT" && zip -q -r "$WORK/missing-nuspec.nupkg" . -x '*.nuspec')
run_reject "${GATE[@]}" package "$WORK/missing-framework.nupkg" 1.2.3 "$(receipt)"
run_reject "${GATE[@]}" package "$WORK/missing-readme.nupkg" 1.2.3 "$(receipt)"
run_reject "${GATE[@]}" package "$WORK/missing-nuspec.nupkg" 1.2.3 "$(receipt)"
cp "$PACKAGE_ROOT/RPF.PresentationCore.nuspec" "$PACKAGE_ROOT/Second.nuspec"
(cd "$PACKAGE_ROOT" && zip -q -r "$WORK/duplicate-nuspec.nupkg" .)
run_reject "${GATE[@]}" package "$WORK/duplicate-nuspec.nupkg" 1.2.3 "$(receipt)"
find "$PACKAGE_ROOT" -name Second.nuspec -delete
cat >"$PACKAGE_ROOT/RPF.PresentationCore.nuspec" <<'XML'
<?xml version="1.0"?><package><metadata><id>Wrong</id><id>Wrong</id><version>1.2.3</version></metadata></package>
XML
(cd "$PACKAGE_ROOT" && zip -q -r "$WORK/duplicate-id.nupkg" .)
run_reject "${GATE[@]}" package "$WORK/duplicate-id.nupkg" 1.2.3 "$(receipt)"
cat >"$PACKAGE_ROOT/RPF.PresentationCore.nuspec" <<'XML'
<?xml version="1.0"?><package><metadata><version>1.2.3</version></metadata></package>
XML
(cd "$PACKAGE_ROOT" && zip -q -r "$WORK/missing-id.nupkg" .)
run_reject "${GATE[@]}" package "$WORK/missing-id.nupkg" 1.2.3 "$(receipt)"
cat >"$PACKAGE_ROOT/RPF.PresentationCore.nuspec" <<'XML'
<?xml version="1.0"?><package><metadata><id>Wrong</id><version>1.2.3</version></metadata></package>
XML
(cd "$PACKAGE_ROOT" && zip -q -r "$WORK/wrong-id.nupkg" .)
run_reject "${GATE[@]}" package "$WORK/wrong-id.nupkg" 1.2.3 "$(receipt)"
mkdir -p "$PACKAGE_ROOT/validation"
printf 'forbidden\n' >"$PACKAGE_ROOT/validation/test.txt"
(cd "$PACKAGE_ROOT" && zip -q -r "$WORK/forbidden.nupkg" .)
run_reject "${GATE[@]}" package "$WORK/forbidden.nupkg" 1.2.3 "$(receipt)"

ALLOWED="$WORK/allowed"
mkdir -p "$ALLOWED"
cp "$CANDIDATE" "$ALLOWED/PresentationCore.dll"
printf '%s\n\n' "$ALLOWED/PresentationCore.dll" >"$WORK/references.txt"
cat >"$WORK/assets.json" <<'JSON'
{"libraries":{"RPF.PresentationCore/1.2.3":{}}}
JSON
run_pass "${GATE[@]}" references "$WORK/references.txt" "$WORK/assets.json" "$ALLOWED" 1.2.3 "$(receipt)"
printf '%s\n%s\n' "$ALLOWED/PresentationCore.dll" "$REFERENCE" >"$WORK/references-forbidden.txt"
run_reject "${GATE[@]}" references "$WORK/references-forbidden.txt" "$WORK/assets.json" "$ALLOWED" 1.2.3 "$(receipt)"
cat >"$WORK/assets-missing.json" <<'JSON'
{"libraries":{}}
JSON
run_reject "${GATE[@]}" references "$WORK/references.txt" "$WORK/assets-missing.json" "$ALLOWED" 1.2.3 "$(receipt)"
cat >"$WORK/assets-null.json" <<'JSON'
null
JSON
cat >"$WORK/assets-no-libraries.json" <<'JSON'
{}
JSON
run_reject "${GATE[@]}" references "$WORK/references.txt" "$WORK/assets-null.json" "$ALLOWED" 1.2.3 "$(receipt)"
run_reject "${GATE[@]}" references "$WORK/references.txt" "$WORK/assets-no-libraries.json" "$ALLOWED" 1.2.3 "$(receipt)"
printf '%s\n%s\n' "$ALLOWED/PresentationCore.dll" "$ALLOWED/PresentationCore.dll" >"$WORK/references-duplicate.txt"
run_reject "${GATE[@]}" references "$WORK/references-duplicate.txt" "$WORK/assets.json" "$ALLOWED" 1.2.3 "$(receipt)"

FEED="$WORK/feed"
mkdir -p "$FEED/nested"
cp "$WORK/valid.nupkg" "$FEED/nested/RPF.PresentationCore.1.2.3.nupkg"
(cd "$FEED" && sha256sum nested/RPF.PresentationCore.1.2.3.nupkg) >"$WORK/feed.sha256"
run_pass "${GATE[@]}" feed "$FEED" "$WORK/feed.sha256" "$EVIDENCE/feed.json"
printf '%064d  nested/RPF.PresentationCore.1.2.3.nupkg\n' 0 >"$WORK/feed-wrong.sha256"
run_reject "${GATE[@]}" feed "$FEED" "$WORK/feed-wrong.sha256" "$(receipt)"
cat "$WORK/feed.sha256" "$WORK/feed.sha256" >"$WORK/feed-duplicate.sha256"
run_reject "${GATE[@]}" feed "$FEED" "$WORK/feed-duplicate.sha256" "$(receipt)"
printf 'bad manifest\n' >"$WORK/feed-malformed.sha256"
run_reject "${GATE[@]}" feed "$FEED" "$WORK/feed-malformed.sha256" "$(receipt)"
printf '%064d  ../escape.nupkg\n' 0 >"$WORK/feed-escape.sha256"
run_reject "${GATE[@]}" feed "$FEED" "$WORK/feed-escape.sha256" "$(receipt)"
printf '%064d  /absolute.nupkg\n' 0 >"$WORK/feed-absolute.sha256"
printf '%064d  \n' 0 >"$WORK/feed-empty-path.sha256"
run_reject "${GATE[@]}" feed "$FEED" "$WORK/feed-absolute.sha256" "$(receipt)"
run_reject "${GATE[@]}" feed "$FEED" "$WORK/feed-empty-path.sha256" "$(receipt)"
EMPTY_FEED="$WORK/empty-feed"
mkdir -p "$EMPTY_FEED"
: >"$WORK/feed-empty.sha256"
run_reject "${GATE[@]}" feed "$EMPTY_FEED" "$WORK/feed-empty.sha256" "$(receipt)"
OTHER_FEED="$WORK/other-feed"
mkdir -p "$OTHER_FEED"
cp "$WORK/valid.nupkg" "$OTHER_FEED/Other.1.2.3.nupkg"
(cd "$OTHER_FEED" && sha256sum Other.1.2.3.nupkg) >"$WORK/feed-other.sha256"
run_reject "${GATE[@]}" feed "$OTHER_FEED" "$WORK/feed-other.sha256" "$(receipt)"

cat >"$EVIDENCE/summary.json" <<JSON
{
  "success": true,
  "tests": $COUNT,
  "passed": $PASSED,
  "scope": "MetadataInspector and DeliveryGate positives plus coherent rejection cases"
}
JSON
printf 'tool self-test passed: %d/%d\n' "$PASSED" "$COUNT"
