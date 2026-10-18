# Private TextChange / TextChangedEventArgs official-caller preparation V2081

Preparation only. No build, runtime replay, tests, Git operations, Python, or live repository changes performed by the preparer. Root alone executes the commands below. All generated outputs belong under this scratch directory. No validation outcome is asserted.

Inspected live declarations: `System.Windows.Controls.TextChange` and `System.Windows.Controls.TextChangedEventArgs` in `/workspace/ReactivePresentationFoundation/src/RPF.PresentationFramework/`. The official caller uses canonical two/three-argument constructors, all getters and base defaults, retained supplied collection/null, six enum values and four out-of-range values, null-id precedence, and typed protected handler dispatch through a derived class. TextChange getter defaults use `RuntimeHelpers.GetUninitializedObject`, explicitly because no public constructor exists. It makes no text editor event-production claim.

OfficialReferences.props reuses the v2018 genuine-reference path/hash enforcement unchanged, pinning Microsoft.WindowsDesktop.App.Ref 10.0.13's PresentationFramework, PresentationCore, WindowsBase and System.Xaml. The genuine caller has no candidate reference/project reference and is RIDless net10.0. The separate host compiles only framework code; its custom ALC loads the unchanged frozen genuine DLL against the actual actor.

CallerHost/ClosureGuard.cs is copied byte-for-byte from `/tmp/recovery-v1819-harness/CollectionViewFactoryContractParityV1786/CallerHost/ClosureGuard.cs`. Program.cs retains that host's sealing, preloading, custom ALC, audit and JSON pattern, replacing only the collection-view dispatch/result details and adding byte-exact frozen-actor manifest enforcement. All eight actual actor hashes are frozen in EXPECTED-ACTOR-SHA256SUMS, copied from `/tmp/recovery-v2057-actor/CANDIDATE-SHA256SUMS`. Every actor is physically loaded and verified by path, full assembly identity, hash, MVID and ALC; canonical WPF strong identities are enforced. Non-baseline dependencies follow the existing host fallback policy. This does not claim every runtime dependency belongs to the eight-entry baseline.

Root commands (fresh output paths required; run once):

```bash
cd /workspace/scratch/text-args-caller-v2081
export DOTNET_ROOT=/workspace/toolchains/dotnet
export DOTNET_CLI_HOME=/workspace/toolchains/dotnet-home
export NUGET_PACKAGES=/workspace/toolchains/nuget
DOTNET=/workspace/toolchains/dotnet/dotnet
RUNTIME=/tmp/recovery-v1201-runtime13/dotnet
OFFICIAL=/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0
ACTOR=/tmp/recovery-v2057-actor
FIXTURE=/workspace/scratch/text-args-caller-v2081
mkdir "$FIXTURE/receipts" "$FIXTURE/frozen"
(cd "$ACTOR" && sha256sum -c "$FIXTURE/EXPECTED-ACTOR-SHA256SUMS") > "$FIXTURE/receipts/actor-before.log"
cmp "$ACTOR/CANDIDATE-SHA256SUMS" "$FIXTURE/EXPECTED-ACTOR-SHA256SUMS"
"$DOTNET" build "$FIXTURE/GenuineCaller/GenuineCaller.csproj" -c Release -p:RuntimeIdentifier= -p:OfficialReferenceDirectory="$OFFICIAL" > "$FIXTURE/receipts/genuine-build.log" 2>&1
cp "$FIXTURE/GenuineCaller/bin/Release/net10.0/TextArgsOfficialCallerV2081.dll" "$FIXTURE/frozen/"
(cd "$FIXTURE/frozen" && sha256sum TextArgsOfficialCallerV2081.dll > CALLER-SHA256SUMS)
chmod a-w "$FIXTURE/frozen/TextArgsOfficialCallerV2081.dll"
"$DOTNET" build "$FIXTURE/CallerHost/CallerHost.csproj" -c Release -p:RuntimeIdentifier= -p:SelfContained=false -p:UseAppHost=false > "$FIXTURE/receipts/host-build.log" 2>&1
HOST="$FIXTURE/CallerHost/bin/Release/net10.0/CallerHost.dll"
"$RUNTIME" "$HOST" "$FIXTURE/frozen/TextArgsOfficialCallerV2081.dll" "$ACTOR" "$FIXTURE/receipts/replay.json" > "$FIXTURE/receipts/replay.log" 2>&1
bash "$FIXTURE/run-compiler-controls.sh" "$DOTNET" "$OFFICIAL" "$FIXTURE/compiler-controls" > "$FIXTURE/receipts/compiler-controls.log" 2>&1
bash "$FIXTURE/run-closure-controls.sh" "$RUNTIME" "$HOST" "$ACTOR" "$FIXTURE/closure-controls" > "$FIXTURE/receipts/closure-controls.log" 2>&1
(cd "$FIXTURE/frozen" && sha256sum -c CALLER-SHA256SUMS) > "$FIXTURE/receipts/caller-after.log"
(cd "$ACTOR" && sha256sum -c "$FIXTURE/EXPECTED-ACTOR-SHA256SUMS") > "$FIXTURE/receipts/actor-after.log"
```

The pinned runtime configuration requires installed .NET 10.0.13 with RollForward=Disable. Commands use the existing /tmp/recovery-v1201-runtime13 runtime for replay and the toolchains SDK for builds; the toolchains shared runtime currently has 10.0.12, so it cannot execute the pinned host. The existing SDK pin is 11.0.100-rc.2.26504.105. Inspect build logs and `GenuineCaller/obj/Release/net10.0/resolved-references.txt` before treating the frozen caller as genuine. Runtime success requires 73 explicit checks and an unchanged caller hash; JSON includes all eight loaded baseline actors and their hashes/MVIDs.

Compiler controls are three independent genuine-SDK compilations, expecting CS1729 for zero-argument TextChangedEventArgs, CS1729 for a public TextChange constructor and CS0200 for an attempted Offset setter. Controls compile a separate project and never rebuild the frozen genuine positive caller. Runtime controls retain the proven fifteen missing/tampered closure cases in separate private copies. The added exact actor manifest check intentionally rejects altered manifests before parsing. Root should inspect each negative log to distinguish intended guard rejection from unrelated host failure.

No Microsoft WPF runtime oracle is available here. This harness checks official reference source/ABI compatibility and actual candidate behavior only. It does not prove full WPF text editing parity, nor substitute for root's strict build, metadata parity, coverage or broader integration checks.
