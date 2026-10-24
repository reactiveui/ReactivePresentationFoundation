#!/usr/bin/env bash
set -euo pipefail
source /home/rpf/rpf-env.sh
workspace=/mnt/d/Projects/Github/chrispulman/ReactivePresentationFoundation
repo=/root/rpf-cleanup-validation
logs="$workspace/artifacts/deferred-current290"
cp "$workspace/tests/RPF.Presentation.Tests/CalendarDateChangedEventArgsTests.cs" "$repo/tests/RPF.Presentation.Tests/CalendarDateChangedEventArgsTests.cs"
cp "$workspace/tests/RPF.Presentation.Tests/TextBlockInlineInsertionTests.Changes.cs" "$repo/tests/RPF.Presentation.Tests/TextBlockInlineInsertionTests.Changes.cs"
cd "$repo"
for tfm in net10.0 net11.0; do
 dotnet build tests/RPF.Presentation.Tests/RPF.Presentation.Tests.csproj -c Release -f "$tfm" --no-restore -p:BuildProjectReferences=false -m:1 -nr:false > "$logs/calendar-linux-build-$tfm.txt" 2>&1
 dotnet "tests/RPF.Presentation.Tests/bin/Release/$tfm/RPF.Presentation.Tests.dll" --treenode-filter '/*/*/CalendarDateChangedEventArgsTests/*' --progress off --no-ansi > "$logs/calendar-linux-$tfm.txt" 2>&1
 sha256sum "tests/RPF.Presentation.Tests/bin/Release/$tfm/RPF.Presentation.Tests.dll" "tests/RPF.Presentation.Tests/bin/Release/$tfm/PresentationFramework.dll" > "$logs/calendar-linux-identities-$tfm.txt"
 printf '%s_calendar_exit=0\n' "$tfm"
done
