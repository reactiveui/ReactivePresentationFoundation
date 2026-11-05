#!/usr/bin/env bash
set -eu

script_directory=$(CDPATH= cd -- "$(dirname -- "$0")" && pwd)
assembly=${RPF_PROBE_ASSEMBLY:-"$script_directory/bin/Release/net10.0/ColdDictionaryConverterRpf.dll"}
if [ ! -f "$assembly" ]; then
    printf 'Build the test project first: %s was not found.\n' "$assembly" >&2
    exit 1
fi

failures=0
while read -r location format initialized missing; do
    directory=$(mktemp -d "${TMPDIR:-/tmp}/rpf-converter-XXXXXXXX")
    printf 'Scenario: %s %s, initialized=%s, missing=%s\n' "$location" "$format" "$initialized" "$missing"
    if ! RPF_PROBE_LOCATION="$location" RPF_PROBE_FORMAT="$format" \
        RPF_PROBE_INITIALIZED="$initialized" RPF_PROBE_MISSING="$missing" \
        RPF_PROBE_DIRECTORY="$directory" dotnet "$assembly" --minimum-expected-tests 1; then
        failures=$((failures + 1))
    fi
    rm -f -- "$directory/source.$format"
    rmdir -- "$directory"
done <<'CASES'
file xaml 0 0
file xaml 1 0
file baml 0 0
file baml 1 0
file xaml 0 1
file baml 1 1
package xaml 0 0
package xaml 1 0
package baml 0 0
package baml 1 0
package stream 0 0
package stream 1 0
package dispose 0 0
package dispose 1 0
package dispose-baml 1 0
package dispose-xaml 1 0
package dispose-valid 1 0
CASES

if [ "$failures" -ne 0 ]; then
    printf '%s scenario(s) failed.\n' "$failures" >&2
    exit 1
fi
