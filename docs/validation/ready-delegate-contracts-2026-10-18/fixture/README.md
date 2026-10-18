# Ready delegate host hardening v3505

Private source proposal copied from v3493 and addressing v3504 review. READY for root source review/build only. No managed execution, build, test, syntax check, seal, Git operation or live product/document write was performed. Expected counts below require root measurement.

The unchanged exercises require 16 ThreadMessage ref-mutation cases, 12 item/sender/args identity cases, multicast order and exception identity/short circuit, totaling 34 entered callbacks. Caller observations now report honest runtime Location (empty for stream loads), MVID and full public key. The host separately records pinned source paths. No Location value is synthesized. Every emitted selected typed callsite, including lowered lambda targets, must still be NoInlining; exactly 20 distinct genuine selected MemberRefs and exactly two genuine WB/PF AssemblyRefs are required. Actual callsite count is measured separately.

The manifest is captured once, SHA-checked and deserialized from that read-only byte snapshot. Every caller, candidate, support, genuine reference and host metadata PE is captured once and verified by SHA/full identity/MVID; all metadata inspection uses those same bytes. Caller/candidates/support execute with LoadFromStream over their snapshots. Sources are likewise captured against their pins. Retained-path hashes and exact isolated directories are checked again after execution, but those path checks are evidence about retained inputs, not the byte-identity mechanism. Reparse points in every input path component are rejected at capture/postcheck; a replacement during capture still must match the supplied byte hash. Root must separately attest the already-running host and runtime bootstrap/toolchain provenance.

Before any candidate load, the host captures the exact active-runtime DLL catalog, subscribes to AppDomain.AssemblyLoad, and checks the complete baseline. Only the pinned executing host in Default, exact pinned active-runtime DLLs in Default, and the caller/candidates/support loaded through the guarded snapshot loader are allowed. Events retain failures even for another ALC later unloaded. Repeated full inventories reject unknown Default, LoadFile, other custom ALC and dynamic assemblies. Baseline/events/final inventory are retained in report/failure evidence and global.loads.json. The event handler records violations instead of throwing through the runtime loader; a subsequent audit check rejects the run. It is an observation gate, not an execution sandbox. The subscription detaches in finally, including failed construction.

The runtime catalog is trusted bootstrap input captured before candidates; loaded runtime/host location, full identity, MVID, full key and retained hash must match. This does not reconstruct pre-process runtime/host execution bytes. Root provenance remains necessary. Unknown host tools are rejected; the only admitted host-tool assembly is the manifest-pinned executing host. BCL delegation never probes candidate directories.

Selected owner identities/full keys must match SHA-pinned genuine 10.0.13 references. Optional WPF support PC/System.Xaml/System.Windows.Input.Manipulations retains its own genuine SHA-pinned identity/full key. Real non-WPF support retains its exact manifest identity; no invented WPF authority. Every support pin must be actually demanded; surplus admission fails. Unknown WPF support remains closed pending root authority review.

`guardedAlcNativeRequestsObserved` counts only requests reaching GuardedContext.LoadUnmanagedDll, which denies them. Zero does **not** establish zero process native requests or cover direct P/Invoke, NativeLibrary.Load, runtime/native activity or another ALC. Root must independently inspect selected product source/PE/native imports and prove real typed MSG/args bodies plus Runtime+Managed/no-body delegate methods. Those body/native/full-metadata gates remain independent and are explicitly unevaluated by this replay. No Windows native messages, pump/filter dispatch, DataGrid production or BeginInvoke/EndInvoke behavior is claimed.

Root work order:

1. Finish the current DVC gate; integrate only the two v3483 reviewed genuine delegate declarations, then fresh-build actual WB/PF and their real graph with generators/analyzers. Preserve generated MSG, compiler inputs and binlogs. Old frozen owners are historical inputs, not post-integration evidence.
2. Run v3483 full metadata/native-layout/body proofs independently. Genuine source authority remains dotnet/wpf commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`, with upstream guidance in v3483 and included DOTNET-WPF-LICENSE.txt. This fixture uses repository MIT LICENSE.
3. Review/build these sources. Compile caller once exclusively against genuine REF WB/PF and inspect actual Csc references/binlog; retain identical caller bytes across normal candidate/official attempts. Stage only actual owners and demanded genuine support into exact isolated directories.
4. Pin sources/tool/runtime/build provenance, prepare a fresh manifest, and run on standalone runtime exactly 10.0.13 with ReadyToRun disabled. Preserve every failed attempt. Do not add substitute products/parents to satisfy the exercise.
5. Measure 20 resolved selected MemberRefs, actual typed callsites, 34 callbacks, four selected types/two owners, exact support closure, zero observed guarded native requests and no unknown/global Default WPF loads. Execute the root-only controls in NEGATIVES.md; no outcomes are asserted here.

Root-only commands, not executed:

```sh
proposal=/workspace/scratch/ready-delegate-host-hardening-v3505
run=/tmp/ready-delegate-root-v3505
sdk=/workspace/toolchains/dotnet/dotnet
runtime=/tmp/recovery-v1201-runtime13/dotnet
mkdir -p "$run/build/caller" "$run/build/host" "$run/build/prepare" "$run/caller" "$run/candidates"
"$sdk" build "$proposal/caller/Caller.csproj" -c Release -o "$run/build/caller" -p:BaseIntermediateOutputPath="$run/obj/caller/" -bl:"$run/caller.binlog"
"$sdk" build "$proposal/host/Host.csproj" -c Release -o "$run/build/host" -p:BaseIntermediateOutputPath="$run/obj/host/" -bl:"$run/host.binlog"
"$sdk" build "$proposal/prepare/Prepare.csproj" -c Release -o "$run/build/prepare" -p:BaseIntermediateOutputPath="$run/obj/prepare/" -bl:"$run/prepare.binlog"
cp "$run/build/caller/ReadyDelegateContractsReferenceCaller.dll" "$run/caller/"
cp FRESH_PRODUCT_GRAPH/WindowsBase.dll FRESH_PRODUCT_GRAPH/PresentationFramework.dll "$run/candidates/"
# Add only real support demanded by the actual exercise, with reviewed provenance.
"$runtime" "$run/build/prepare/Prepare.dll" "$proposal" "$run/caller/ReadyDelegateContractsReferenceCaller.dll" "$run/build/host/ReadyDelegateCandidateHost.dll" "$run/candidates" "$run/root-inputs.json"
COMPlus_ReadyToRun=0 "$runtime" "$run/build/host/ReadyDelegateCandidateHost.dll" "$run/root-inputs.json" ACTUAL_PRINTED_MANIFEST_SHA256 "$run/evidence"
```

Keep host build JSON/PDB/obj and all evidence outside the exact caller/candidate DLL directories. Earlier rejection writes stderr and exits 2; rejection after fresh output creation also writes failure.json. Retain raw exit/stdout/stderr independently and discard any success-looking partial report if the process exits nonzero. Expected successful artifacts include callable pairs, caller admission ledger, 20 runtime member bindings, honest owner/type observations, report.json and global.loads.json. Official owners require a separate attempt with identical caller bytes and actual support; failed official attempts stay failures.

Remaining root risks: compilation/lowered lambda flags and opcode counts, real support resolution, runtime initialization, runtime snapshot memory cost, global audit behavior, full product body/metadata gates and process native observation. This source proposal supplies no acceptance or coverage evidence.
