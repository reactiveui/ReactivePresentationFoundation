# Genuine-reference dependency-property caller

`GenuineCaller` compiles the public callback/default ownership consumer against four byte-pinned Microsoft.WindowsDesktop.App.Ref 10.0.13 assemblies. It has no candidate compile reference, product source copy or product project reference. `CallerHost` uses framework APIs, verifies and preloads all eight physical candidate actors in an isolated load context, and invokes the unchanged frozen consumer. The host's non-baseline framework fallback remains in effect; eight required actors do not imply an exhaustive dependency closure.

The executed private v2109 source passed 135/135 checks on frozen actor v2094 using Linux x64 .NET 10.0.13. Caller SHA-256 was `05cb646f34989e82264fd659ce2eed780e7c2fe9c501f2f652b7094a01f8cf2b`; the actor manifest hash was `56746d705b50c598f5f3fe62f0e074f17222e2fe7d07127d9c85c5c84b6b3a25`. A guard-only positive passed, and fifteen copied defective closures were rejected before dispatch. The [dated evidence](../../../docs/validation/dependency-property-callback-ownership-2026-10-18/README.md) retains replay JSON, bounded process receipt, build logs, physical/resolved compile references, frozen hash manifest and control logs. Caller and actor binaries are excluded from this source-only fixture.

From this directory, select a .NET SDK, runtime10.0.13 and genuine reference pack, then build and freeze once. Run output paths must be new. Do not rebuild the consumer after freezing or substitute the runtime implementation as a compile reference.

```sh
set -euo pipefail
sdk=/absolute/path/to/dotnet-sdk/dotnet
runtime=/absolute/path/to/runtime-10.0.13/dotnet
official=/absolute/path/to/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0
actor=/absolute/path/to/verified-actor
caller_fixture=$PWD
mkdir receipts frozen
(cd "$actor" && sha256sum -c "$caller_fixture/EXPECTED-ACTOR-SHA256SUMS") > receipts/actor-before.log
"$sdk" build GenuineCaller/GenuineCaller.csproj -c Release -p:RuntimeIdentifier= -p:OfficialReferenceDirectory="$official" > receipts/genuine-build.log 2>&1
cp GenuineCaller/bin/Release/net10.0/DpCallbackOfficialCallerV2109.dll frozen/
(cd frozen && sha256sum DpCallbackOfficialCallerV2109.dll > CALLER-SHA256SUMS)
chmod a-w frozen/DpCallbackOfficialCallerV2109.dll
"$sdk" build CallerHost/CallerHost.csproj -c Release -p:RuntimeIdentifier= -p:SelfContained=false -p:UseAppHost=false > receipts/host-build.log 2>&1
"$runtime" CallerHost/bin/Release/net10.0/CallerHost.dll "$PWD/frozen/DpCallbackOfficialCallerV2109.dll" "$actor" "$PWD/receipts/replay.json" > receipts/replay.log 2>&1
bash run-closure-controls.sh "$runtime" "$PWD/CallerHost/bin/Release/net10.0/CallerHost.dll" "$actor" /absolute/path/to/new-control-output > receipts/closure-controls.log 2>&1
(cd frozen && sha256sum -c CALLER-SHA256SUMS) > receipts/caller-after.log
(cd "$actor" && sha256sum -c "$caller_fixture/EXPECTED-ACTOR-SHA256SUMS") > receipts/actor-after.log
```

`EXPECTED-ACTOR-SHA256SUMS` deliberately pins v2094. A changed actor requires a newly reviewed eight-entry manifest and explicitly adopted cohort; do not silently rewrite pins. Inspect both zero-warning/error build logs and `GenuineCaller/obj/Release/net10.0/resolved-references.txt`. OfficialReferences.props rejects any of the four WPF references resolved from another path or with another hash. Record caller/actor hashes before and after execution.

All 135 checks are unconditional on the executed path and use actual effective-value writes and public metadata calls. They cover ordinary and attached callback/coercer ownership, unrelated/derived owners, exact virtual Merge/base metadata, omitted and explicit-null defaults, read-only key use and cache updates. They do not assert canonical registration validation order, early publication, rollback, reentry or full metadata parity. Genuine-reference compilation followed by RPF execution is not observation of Microsoft WPF runtime behavior. No public/protected definition is added; full existing surface preservation is checked separately against the RPF v1988 baseline.
