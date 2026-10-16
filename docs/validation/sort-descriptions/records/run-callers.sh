#!/bin/bash
set -uo pipefail
. /workspace/setup/activate.sh
out=/dev/shm/rpf-sort-description-implementation/final-current
host=/workspace/ReactivePresentationFoundation/artifacts/constructor-argument-root/Host/bin/Release/net10.0/DecoratorRecovery.PortableHost.dll
for kind in Genuine SourceSdk; do
 for method in Control ValueContract CollectionContract ImmutableEmptyContract; do
  dotnet "$host" "$out/runtime/SortDescription.$kind.dll" SortDescriptionFoundationCalls "$method" "$out/observations/$kind-$method" RPF.WindowsBase > "$out/records/$kind-$method.txt" 2>&1
  result=$?; echo "$result" > "$out/records/$kind-$method.exit"
  if [ "$result" != 0 ]; then exit "$result"; fi
 done
done
cd "$out"
sha256sum -c records/runtime-before.sha256 > records/runtime-callers-postcheck.txt
