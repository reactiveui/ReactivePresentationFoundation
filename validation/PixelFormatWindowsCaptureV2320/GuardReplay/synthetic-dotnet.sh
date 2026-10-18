#!/bin/sh
# SYNTHETIC TEST DATA. This executable never invokes an SDK or native oracle.
set -eu
: "${SYNTHETIC_DOTNET_CALL_LOG:?host must set a per-case call log}"
printf '%s\n' "$*" >> "$SYNTHETIC_DOTNET_CALL_LOG"
if [ "$#" -ne 1 ]; then
    printf '%s\n' 'SYNTHETIC unexpected invocation: no SDK/build/capture is permitted' >&2
    exit 97
fi
case "$1" in
    --info) printf '%s\n' 'SYNTHETIC TEST DATA: incompatible zero SDK; no genuine SDK execution' ;;
    --list-sdks) printf '%s\n' '0.0.0 [SYNTHETIC TEST DATA]' ;;
    --list-runtimes)
        printf '%s\n' 'Microsoft.NETCore.App 0.0.0 [SYNTHETIC TEST DATA]' 'Microsoft.WindowsDesktop.App 0.0.0 [SYNTHETIC TEST DATA]'
        ;;
    *) printf '%s\n' 'SYNTHETIC unexpected invocation: oracle/build prohibited' >&2; exit 97 ;;
esac
