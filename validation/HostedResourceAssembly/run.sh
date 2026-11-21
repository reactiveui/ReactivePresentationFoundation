#!/usr/bin/env bash
set -euo pipefail

if [ "$#" -ne 2 ]; then
    printf 'Usage: %s HOSTFXR_LIBRARY HOST_HEADER_DIRECTORY\n' "$0" >&2
    exit 2
fi

repository=$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)
output="$repository/tests/RPF.Wpf.Skia.Tests/bin/Release/net10.0"
temporary=$(mktemp -d)
trap 'rm -rf "$temporary"' EXIT
cc -Wall -Wextra -Werror -I "$2" "$repository/validation/HostedResourceAssembly/host.c" -ldl -o "$temporary/host"
export LD_LIBRARY_PATH="$output/runtimes/linux-x64/native${LD_LIBRARY_PATH:+:$LD_LIBRARY_PATH}"
for method in RunComponent Run; do
    "$temporary/host" "$1" "$output/RPF.Wpf.Skia.Tests.runtimeconfig.json" "$output/RPF.Wpf.Skia.Tests.dll" "$method"
done

if "$temporary/host" "$1" "$output/RPF.Wpf.Skia.Tests.runtimeconfig.json" "$output/RPF.Wpf.Skia.Tests.dll" RunFailure > "$temporary/negative.log" 2>&1; then
    printf '%s\n' 'The assertion-failure self-check unexpectedly passed.' >&2
    exit 1
else
    status=$?
    if [ "$status" -ne 1 ] || ! [[ $(<"$temporary/negative.log") == *"Managed verification failed"* ]]; then
        cat "$temporary/negative.log" >&2
        exit 1
    fi
fi
printf '%s\n' 'Native-host resource assertions and failure self-check passed.'
