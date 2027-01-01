#!/usr/bin/env bash
# The disposable runner may temporarily enable a second input source.
set -euo pipefail

if [[ "${RUNNER_ENVIRONMENT:-}" != github-hosted || "${RUNNER_OS:-}" != macOS ]]; then
    echo "AppKit verification requires a disposable GitHub-hosted Mac." >&2
    exit 1
fi

results=$(mktemp -d "$RUNNER_TEMP/rpf-appkit.XXXXXX")
project=tests/RPF.Platform.MacOS.Tests
dotnet build "$project" -c Release -r osx-arm64 -p:RPFMacTestFramework=net11.0-macos
app="$project/bin/Release/net11.0-macos/osx-arm64/RPF.Platform.MacOS.Tests.app/Contents/MacOS/RPF.Platform.MacOS.Tests"

run_cases() {
    local directory="$results/$1" minimum="$2" filter="$3"
    shift 3
    "$@" --treenode-filter "$filter" --minimum-expected-tests "$minimum" \
        --zero-tests-policy strict --report-trx --results-directory "$directory" || return 1
    grep -q 'outcome="Passed"' "$directory"/*.trx || return 1
    if grep -q 'outcome="NotExecuted"' "$directory"/*.trx; then
        echo "Skipped native checks in $directory" >&2
        return 1
    fi
}

RPF_ISOLATED_APPKIT_RECENTS=1 run_cases folders 5 '/*/*/MacFolderPanelTests/*' "$app"
run_cases windows 8 '/*/*/(MacWindowNativeTests|MacInputSourceNativeTests)/*' "$app"
# Collect the independent print result even when the input source check fails.
input_status=0
RPF_ISOLATED_APPKIT_INPUT=1 run_cases input 1 '/*/*/MacInputLanguageTests/KeyboardSelectionRoundTrips' "$app" || input_status=$?

# Use separate processes so the signed printing suite can inspect the job
# and the XPS ticket in an isolated queue without using a system printer.
export RPF_ACCEPTED_PRINT_TICKET="$results/accepted.xml"
run_cases panel 1 '/*/*/NativeDialogTests/CaptureAcceptedPrintTicket' "$app"
test -s "$RPF_ACCEPTED_PRINT_TICKET"
dotnet build tests/RPF.Printing.Tests -c Release -f net11.0
run_cases job 1 '/*/*/PrintDialogPrintingTests/AcceptedPanelTicketReachesJob' \
    dotnet tests/RPF.Printing.Tests/bin/Release/net11.0/RPF.Printing.Tests.dll
exit "$input_status"
