#!/usr/bin/env bash
set -euo pipefail
cd /tmp/rpf-dispatcher-operation-callback
. /workspace/setup/activate.sh
export DOTNET_GCHeapHardLimit=80000000 DOTNET_CLI_USE_MSBUILD_SERVER=0 MSBUILDDISABLENODEREUSE=1
gate=$PWD/artifacts/dispatcher-operation-callback/$1
sourceRuntimes=$2
product=$gate/products
filters=()
for file in "$product/"*; do filters+=(! -path "./$(basename "$file")"); done
for suite in windowsbase presentation skia; do
 case "$suite" in windowsbase) stem=RPF.WindowsBase.Tests; project=RPF.WindowsBase.Tests;; presentation) stem=RPF.Presentation.Tests; project=RPF.Presentation.Tests;; skia) stem=RPF.Wpf.Skia.Tests; project=RPF.Wpf.Skia.Tests;; esac
 runtime=$gate/$suite-runtime
 old=$sourceRuntimes/$suite-runtime
 if [ -d "$runtime" ]; then
  test "$suite" = windowsbase
  test ! -f "$gate/windowsbase-runtime-before.sha256"
  test ! -f "$runtime/$stem.dll"
 else
  mkdir "$runtime"
  (cd "$old" && find . -type f ! -path "./$stem.dll" ! -path "./$stem.pdb" ! -path "./$stem.deps.json" ! -path "./$stem.runtimeconfig.json" "${filters[@]}" -exec cp -al --parents -t "$runtime" {} +)
 fi
 cp -a "$product/." "$runtime/"
 if [ "$suite" = windowsbase ]; then actorSource=$PWD/tests/$project/bin/Release/net10.0; else actorSource=$old; fi
 for extension in dll pdb deps.json runtimeconfig.json; do cp -a "$actorSource/$stem.$extension" "$runtime/"; done
 (cd "$runtime" && find . -type f -print0 | sort -z | xargs -0 sha256sum) > "$gate/$suite-runtime-before.sha256"
 set +e
 dotnet "$runtime/$stem.dll" --maximum-parallel-tests 2 --report-trx --results-directory "$gate/$suite-results" > "$gate/$suite-run.txt" 2>&1
 status=$?
 set -e
 printf '%s\n' "$status" > "$gate/$suite-run.exit"
 (cd "$runtime" && sha256sum -c "$gate/$suite-runtime-before.sha256") > "$gate/$suite-runtime-after.txt"
 tail -9 "$gate/$suite-run.txt"
 test "$status" -eq 0
done
mkdir "$gate/runtime"
for extension in dll deps.json runtimeconfig.json; do cp -a "validation/DispatcherOperationCallback/Observer/bin/Release/net10.0/Observer.$extension" "$gate/runtime/"; done
cp artifacts/dispatcher-operation-callback/p2-before/runtime/{RPF.Wpf.Compatibility.dll,Genuine.dll} "$gate/runtime/"
cp "$product/"*.dll "$gate/runtime/"
cp validation/DispatcherOperationCallback/SourceSdk/bin/Release/net10.0/SourceSdk.dll "$gate/runtime/"
for fixture in Genuine SourceSdk; do
 for method in Control StandardDelegateControl Direct Queued Abort AsyncDelegateRuntime; do
  set +e
  dotnet "$gate/runtime/Observer.dll" "$gate/runtime/$fixture.dll" DispatcherOperationCallbackFixture.Caller "$method" "$gate/$fixture-$method" > "$gate/$fixture-$method.txt" 2>&1
  status=$?
  set -e
  printf '%s\n' "$status" > "$gate/$fixture-$method.exit"
  test "$status" -eq 0
 done
done
mkdir "$gate/probe-runtime"
for actor in Measurements Lifetime; do
 for extension in dll deps.json runtimeconfig.json; do cp -a "validation/DispatcherOperationCallback/$actor/bin/Release/net10.0/$actor.$extension" "$gate/probe-runtime/"; done
done
cp "$product/"*.dll "$gate/probe-runtime/"
for tuple in 'Measurements allocation' 'Lifetime lifetime'; do
 read -r actor output <<< "$tuple"
 set +e
 dotnet "$gate/probe-runtime/$actor.dll" > "$gate/$output.json" 2> "$gate/$output.stderr.txt"
 status=$?
 set -e
 printf '%s\n' "$status" > "$gate/$output.exit"
 test "$status" -eq 0
done
(cd "$product" && sha256sum -c "$gate/products.sha256") > "$gate/products-after.txt"
