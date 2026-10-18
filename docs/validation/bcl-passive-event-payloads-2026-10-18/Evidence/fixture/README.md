# BCL-derived passive event payload typed fixture v3548

Source-ready for root review/build only. No managed execution, build, test, syntax check, seal, Git or live product write performed. This directory adapts `ready-delegate-host-hardening-v3505`, preserving immutable captured-byte execution, exact full identity/key/SHA/MVID validation, global baseline/event/final load auditing, active-runtime-only BCL delegation, unknown/Default WPF rejection, exact demanded support closure and the scoped guarded-ALC native counter. No framework or product substitute was authored.

Physical new selected owners: PresentationFramework (WritingCompletedEventArgs/Handler), ReachFramework (XpsSerializationCompletedEventArgs/Handler and XpsSerializationProgressChangedEventArgs/Handler). WindowsBase is an optional real support assembly only if actually demanded. Reach XpsWritingProgressChangeLevel is an existing signature prerequisite, not a newly selected payload/type contract. BCL AsyncCompletedEventArgs and ProgressChangedEventArgs remain their genuine active-runtime owners; no fake parents or empty event tuples are used.

The caller is compiled once against SHA-pinned genuine Microsoft.WindowsDesktop.App.Ref 10.0.13 PF/Reach assemblies. Reuse the exact caller DLL for product and official data-only runs. All 22 cases call the same NoInlining `Exercise` helper, containing exactly one callsite for each of the expected 11 distinct selected MemberRefs: three payload constructors, two progress getters, three delegate constructors and three Invoke. Metadata admission independently derives signatures from the pinned genuine REF owners and checks the emitted token set/callsites/common helper. These counts are source expectations, not measured compiler output. Root must validate actual emitted output; a mismatch is a setup issue to fix, not permission to relabel a guessed count.

Five additional inherited BCL getter MemberRefs/callsites are tracked separately: AsyncCompletedEventArgs.Cancelled/Error/UserState and ProgressChangedEventArgs.ProgressPercentage/UserState. Explicit BCL helper parameter types prevent inherited accesses becoming apparent WPF members. The metadata gate requires the genuine BCL declaring AssemblyRef and exact getter signatures; runtime resolution requires exact return shapes, zero parameters, physical Default-context active-runtime catalog pins, and matching base-type observations.

Cases: 12 completion combinations (two cancellation values × null/non-null error × null/reference/boxed state); seven raw progress vectors (undefined enum and signed extremes, negative page/percentage and percentage >100); two null-args deliveries with both null/non-null sender; one exception case with simultaneous cancellation/error and raw extremes. Every case constructs all three payloads. Every normal case invokes each multicast delegate twice, preserving exact sender/args identity; the exception case proves each second invocation is skipped and the original exception object is propagated. Expected entered callbacks: 21×6 + 3 = 129. Expected constructor executions: 22×3 = 66. State mutation remains visible through retained reference identity. These are passive payload/callback checks, not event-source, asynchronous, Windows or serializer/backend tests.

Caller/source provenance is seven exact source/project pins, including the preparer source/project; host and caller binary pins are separately retained. The compiled negative fixture is a root tool, not product support. Full metadata parity (including constructor parameter names/nullability/attributes, progress storage field details, and delegate runtime members), product body/source/native PE checks, coverage and process-level native observations remain independent root gates. The host only compares selected physical types/base types/flags and callable signatures. Its native counter sees only requests reaching GuardedContext.LoadUnmanagedDll; direct NativeLibrary/PInvoke or other ALC activity is outside that counter.

Source authority and licensing for the products remain in the two proposed payload task directories. This fixture retains the v3505 MIT licenses. REF SHA pins: PF `bc08e2cdc2396a5ba481c77184c529c201e6d234de4d7b5773241a61cf1a02a8`; Reach `e0778034b9a4f63dd36c01c0be81bd30eed44587094a63798d0283242e46e482`.

## Root-only build and positive commands (not executed)

Set `proposal` to this directory, `run` to a fresh absolute directory, `sdk` to the reviewed SDK executable, and `runtime` to the exact 10.0.13 dotnet executable. Stage root-built candidate DLLs (owners plus only genuine demanded support) into `$run/candidates`. Keep caller DLL alone in `$run/caller`; build outputs/deps/PDBs stay elsewhere. Retain binlogs, toolchain provenance and all raw output. Use separate genuine official implementation DLL staging for the official CLR data-only comparison; do not execute REF assemblies or use them as candidate implementations.

```sh
"$sdk" build "$proposal/caller/Caller.csproj" -c Release -o "$run/build/caller" -p:BaseIntermediateOutputPath="$run/obj/caller/" -bl:"$run/caller.binlog"
"$sdk" build "$proposal/host/Host.csproj" -c Release -o "$run/build/host" -p:BaseIntermediateOutputPath="$run/obj/host/" -bl:"$run/host.binlog"
"$sdk" build "$proposal/prepare/Prepare.csproj" -c Release -o "$run/build/prepare" -p:BaseIntermediateOutputPath="$run/obj/prepare/" -bl:"$run/prepare.binlog"
mkdir -p "$run/caller"
cp "$run/build/caller/BclEventPayloadReferenceCaller.dll" "$run/caller/"
"$runtime" "$run/build/prepare/Prepare.dll" "$proposal" "$run/caller/BclEventPayloadReferenceCaller.dll" "$run/build/host/BclEventPayloadCandidateHost.dll" "$run/candidates" "$run/root-inputs.json" >"$run/root-inputs.sha256"
read -r manifest_sha <"$run/root-inputs.sha256"
COMPlus_ReadyToRun=0 "$runtime" "$run/build/host/BclEventPayloadCandidateHost.dll" "$run/root-inputs.json" "$manifest_sha" "$run/evidence" >"$run/stdout.txt" 2>"$run/stderr.txt"
```

For the official attempt, stage official PF/Reach implementation bytes plus only actually demanded official support into `$run/official-candidates`, keeping the exact same caller and host:

```sh
"$runtime" "$run/build/prepare/Prepare.dll" "$proposal" "$run/caller/BclEventPayloadReferenceCaller.dll" "$run/build/host/BclEventPayloadCandidateHost.dll" "$run/official-candidates" "$run/official-inputs.json" >"$run/official-inputs.sha256"
read -r official_sha <"$run/official-inputs.sha256"
COMPlus_ReadyToRun=0 "$runtime" "$run/build/host/BclEventPayloadCandidateHost.dll" "$run/official-inputs.json" "$official_sha" "$run/official-evidence" >"$run/official.stdout.txt" 2>"$run/official.stderr.txt"
```

Successful data-only CLR replay is not Windows behavior evidence. Do not reduce the admission rules for official replay. Candidate/delegated BCL/full load evidence includes actual SHA, full identity, MVID, full key, source path, runtime location and load context. Caller/candidates loaded from streams have deliberately empty runtime locations.
