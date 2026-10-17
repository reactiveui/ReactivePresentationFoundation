# Actual CSV execution harness — V222 root handoff

READY for root build/review. No product or harness build, test, native transfer, coverage collection, commit or push was performed by this worker. Compilation and measured acceptance remain pending. This harness exercises actual public source behavior and real native OS transfer with source-guided expectations. The frozen V214 caller's genuine Windows Clipboard runtime attempt on Linux remains blocked; this harness cannot turn that observation into a genuine runtime pass.

One unfiltered TUnit case invokes every numeric format through the unchanged genuine-reference V214 caller, including CSV/XAML independence, absence/empty/whitespace/Unicode, invalid enum types and parameter names, null precedence and no backend access on invalid arguments. It then uses the **actual** RustClipboardBackend in the collector process for Text, UnicodeText, RTF, HTML, CSV, XAML and unknown binary reads and unsupported string rejection. These calls cover all true/false short-circuit paths of the changed text whitelist through real FFI. Separate actual native writer/reader processes additionally prove OS clipboard ownership and transfer with a bounded READY/read/RELEASE handshake. Writer stays alive until reader success; both children are reaped on failure. No private reflection, rewritten framework IL or fake FFI is used.

The launcher freezes recursive actor, runner, fixture and authored source/build-input inventories, matches actual product PE/PDB GUID+stamp+age and changed executable document SHA256, validates native provenance against current Rust sources, and checks all actor DLLs have full-identity private references and explicit runtime dependency entries. During instrumentation the parent and native children check immutable actor/source SHA and loaded runner paths/MVIDs; mutable runner byte hashes are reserved for independent before/after checks. Native library path/hash is checked from actual loaded process modules. Audit PID is the observed process's own PID; `/proc` ancestry must include the parent-owned collector process and launcher. Native receipts also match the parent's exact child PID, nonce and operation. This bounded lineage implementation is Linux only.

Freeze all source/build inputs before collection. Any concurrent source edit, extra runner file, missing receipt, stale actor, missing display or failed transfer rejects acceptance. The root-created Xorg dummy session `DISPLAY=:122` is a real X server suitable for this check while its owner remains alive; a missing session is a failure, with no skip or invented success.

## Root execution recipe

Use fresh external directories. The complete actor must include freshly rebuilt PC/PF/WpfSkia/Rust, matching symbols, current System.Xaml/RPF.WindowsBase/Core, rebuilt actual WindowsBase facade, exact genuine net10 System.Windows.Extensions, managed package dependencies, and actual first-party native libraries plus their original current provenance manifest. Do not reuse the stale Oct16 copies under the pre-rebuild Rust output. Preserve root's broader required-framework/analyzer/global gates separately.

```sh
DOTNET=/workspace/toolchains/dotnet/dotnet
REPO=/workspace/ReactivePresentationFoundation
TASK=$REPO/validation/ClipboardCsvActualV222
BASE=/workspace/scratch/clipboard-csv-v222-final
ACTOR=$BASE/actor
RUNNER=$BASE/runner
FIXTURE=$BASE/fixture
REFS=$BASE/actor.props
# After root's final System.Xaml/PC/PF rebuild, refresh remaining actual consumers.
"$DOTNET" build "$REPO/src/RPF.Wpf.Skia/RPF.Wpf.Skia.csproj" -c Release -f net10.0 -p:BuildProjectReferences=false --disable-build-servers
"$DOTNET" build "$REPO/src/RPF.Platform.Rust/RPF.Platform.Rust.csproj" -c Release -f net10.0 -p:BuildProjectReferences=false --disable-build-servers
"$DOTNET" build "$REPO/src/RPF.WindowsBase.Facade/RPF.WindowsBase.Facade.csproj" -c Release -f net10.0 -p:BuildProjectReferences=false --disable-build-servers
# Publish existing probe only to obtain the complete real dependency/package closure.
"$DOTNET" publish "$REPO/tools/ClipboardProbe/ClipboardProbe.csproj" -c Release -p:BuildProjectReferences=false -o "$ACTOR" --disable-build-servers
cp "$REPO/src/RPF.WindowsBase.Facade/bin/Release/net10.0/WindowsBase.dll" "$REPO/src/RPF.WindowsBase.Facade/bin/Release/net10.0/WindowsBase.pdb" "$ACTOR/"
cp "$REPO/artifacts/native/linux-x64/"* "$ACTOR/"
# Confirm PC/PF/System.Xaml hashes match authoritative final producers, and all PDBs exist.
# No copying canonical Windows implementations into this actor.
"$DOTNET" build "$TASK/Pack/Pack.csproj" -c Release
"$DOTNET" build "$TASK/Launcher/Launcher.csproj" -c Release
"$DOTNET" "$TASK/Pack/bin/Release/net10.0/ClipboardCsvPackV222.dll" freeze "$REPO/validation/ClipboardCsvParityV214" "$FIXTURE"
"$DOTNET" "$TASK/Pack/bin/Release/net10.0/ClipboardCsvPackV222.dll" references "$ACTOR" "$REFS"
"$DOTNET" build "$TASK/Focused/Focused.csproj" -c Release -p:CandidateDir="$ACTOR" -p:ActorReferencesFile="$REFS" -p:FixtureDir="$FIXTURE" -o "$RUNNER"
"$DOTNET" build "$TASK/Native/Native.csproj" -c Release -p:CandidateDir="$ACTOR" -p:ActorReferencesFile="$REFS" -o "$BASE/native-build"
cp "$BASE/native-build/"ClipboardCsvNativeV222.{dll,pdb,deps.json,runtimeconfig.json} "$RUNNER/"
DISPLAY=:122 "$DOTNET" "$TASK/Launcher/bin/Release/net10.0/ClipboardCsvLauncherV222.dll" "$ACTOR" "$RUNNER" "$FIXTURE" "$TASK" "$REPO" "$REFS" "$BASE/receipts/run1" "$BASE/results1"
"$DOTNET" run --project "$REPO/validation/ChangedCodeCoverage" -- --source-root "$REPO" --report "$BASE/results1/coverage.cobertura.xml" --receipt "$BASE/receipts/changed-spans.json" --manifest "$TASK/changed-spans.json"
```

All build/run commands above belong to root and are not worker results. Build source paths under the root's frozen actual-product policy. If any output copies differ from final producer bytes, rebuild/stage the closure before creating pins. Rebuild any broader actual consumers/tests with embedded enum constants before replay; PC, its linked Clipboard, PF forwarders, WpfSkia, Rust, facade and both harness applications are the minimal CSV runtime closure. The other enum consumers remain covered by V213's complete source scan and root's broader closure refresh.

Run strict full109 extraction/`--compare` and matching DeclarationProof against **this actor's** PresentationCore as in V209 README, from repository cwd. Root's v220 full109 PASS is reusable only while actual PE hash matches exactly. Run V214 CanonicalMetadata against the same actor for the CSV field gate. Do not substitute audit/compare-source modes.

## Coverage receipt boundary

`changed-spans.json` includes the **whole** current Clipboard.Format expression (108–117), the entire RustClipboardBackend.IsText expression (89–90), and the new DataFormats initializer (22). Re-derive final ranges from the root's stated baseline and final PDB after every edit. Require exact counts >=98% lines and branches per changed executable span and combined scope; run the gate separately for each executable span as well as combined if needed. New enum files remain declaration-only N/A only when actual PE/PDB proof establishes zero owned methods/points. Every whole new executable product file and all required global gates remain additional root requirements; this fixture does not weaken them.

Coverage is **unmeasured**. No exclusions are configured. There is one parent collector report, with the whitelist exercised in-process, so acceptance does not depend on merging independent child reports. Preserve report, exact command, final source/build-input hashes, actor/runner path/SHA/MVID manifests, in-flight parent/child receipts, restoration receipt, baseline/final diff and coverage gate receipts. A report containing only successful serialization, only source calls, only a CSV branch, or only declaration counts cannot establish native decode or full whitelist coverage. Harness source itself is new validation code and has no measured whole-file or global coverage claim here; apply the user's whole-new-code policy before promotion wherever required.
