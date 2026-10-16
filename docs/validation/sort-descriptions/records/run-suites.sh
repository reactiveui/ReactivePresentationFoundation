#!/bin/bash
set -uo pipefail
. /workspace/setup/activate.sh
out=/dev/shm/rpf-sort-description-implementation/final-current
cd "$out/runtime"
for pair in 'WB:RPF.WindowsBase.Tests.dll' 'PF:RPF.Presentation.Tests.dll' 'Skia:RPF.Wpf.Skia.Tests.dll'; do
 kind=${pair%%:*}; actor=${pair#*:}
 dotnet "$actor" --report-trx --results-directory "$out/results-$kind" --maximum-parallel-tests 2 > "$out/records/$kind-run001.txt" 2>&1
 result=$?; echo "$result" > "$out/records/$kind-run001.exit"
 if [ "$result" != 0 ]; then exit "$result"; fi
done
cd "$out"
sha256sum -c records/runtime-before.sha256 > records/runtime-postcheck.txt
