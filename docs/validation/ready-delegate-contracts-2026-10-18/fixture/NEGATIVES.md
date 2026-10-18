# Root-only negative controls (not executed)

Use a successful, reviewed base manifest and fresh attempt paths. Retain raw exit/stdout/stderr, every mutated manifest SHA, input/tool/source hashes and fixture provenance. Each fixture changes one property; the normal caller bytes remain identical except the explicit wrong-member and source-injected load controls. No fixture supplies substitute WB/PF/product code. All expected rejections below are plans, not measured results.

Build the metadata-only fixture preparer separately:

```sh
"$sdk" build "$proposal/negative/NegativeControl.csproj" -c Release -o "$run/build/negative" -p:BaseIntermediateOutputPath="$run/obj/negative/" -bl:"$run/negative.binlog"
```

Prepare/run each single-variable input control; the fixture tool prints the SHA to pass (intentionally wrong only in manifest-sha). It copies exact staged DLLs into a fresh isolated attempt, preserving input source/host/reference pins. Never regenerate a manifest over a corrupted input, except the intentional wrong-member mutation which updates its SHA while preserving identity/MVID.

```sh
for control in manifest-sha file-sha mvid identity extra-file extra-directory wrong-member
 do
    attempt="$run/negative-$control"
    "$runtime" "$run/build/negative/NegativeControl.dll" "$run/root-inputs.json" "$control" "$attempt" >"$run/$control.supplied-sha.txt"
    read -r control_sha <"$run/$control.supplied-sha.txt"
    COMPlus_ReadyToRun=0 "$runtime" "$run/build/host/ReadyDelegateCandidateHost.dll" "$attempt/root-inputs.json" "$control_sha" "$attempt/evidence" >"$attempt/stdout.txt" 2>"$attempt/stderr.txt"
    control_status=$?
    printf '%s\n' "$control_status" >"$attempt/exit.txt"
 done
```

All seven runs must exit 2. Expected gate: manifest-sha rejects the manifest snapshot hash; file-sha rejects the altered candidate bytes before metadata/execution; mvid/identity reject captured PE metadata versus manifest; extra-file/extra-directory reject exact isolated inventory; wrong-member changes the actual emitted caller MemberRef name get_NewItem to get_BadItem at equal length and must reject caller admission before exercise. The tool verifies the modified PE contains the actual wrong MemberRef. Review the raw reason; an unrelated failure is not a demonstrated gate.

Unused real support uses the compiled tool DLL as a genuine non-WPF, otherwise unused support artifact; it must fail actual demanded support closure after the callbacks:

```sh
attempt="$run/negative-unused-support"
"$runtime" "$run/build/negative/NegativeControl.dll" "$run/root-inputs.json" unused-support "$attempt" "$run/build/negative/NegativeControl.dll" >"$run/unused-support.supplied-sha.txt"
read -r control_sha <"$run/unused-support.supplied-sha.txt"
COMPlus_ReadyToRun=0 "$runtime" "$run/build/host/ReadyDelegateCandidateHost.dll" "$attempt/root-inputs.json" "$control_sha" "$attempt/evidence" >"$attempt/stdout.txt" 2>"$attempt/stderr.txt"
control_status=$?
printf '%s\n' "$control_status" >"$attempt/exit.txt"
```

For a successful base with at least one actual support dependency, repeat that command using `missing-support` and omit the final tool-DLL argument. It removes one real support pin and DLL together; expected rejection is the actual unresolved dependency, rather than an extra-file error. A zero-support base cannot demonstrate this control and the fixture tool rejects that setup.

The source-injected load probe preserves the entire 34-callback/20-MemberRef/NoInlining exercise and adds only explicit adversarial loads in Run. Build a separate caller from the genuine references, retaining its compiler binlog and changed source hashes. The unchanged normal caller remains the caller for normal/official attempts.

```sh
probe_source="$run/load-probe-source"
mkdir -p "$probe_source"
cp -a "$proposal/caller" "$proposal/host" "$probe_source/"
sed "/callbackCalls = 0;/r $proposal/negative/LoadProbe.inc" "$proposal/caller/Caller.cs" >"$probe_source/caller/Caller.cs"
"$sdk" build "$probe_source/caller/Caller.csproj" -c Release -o "$run/build/probe-caller" -p:BaseIntermediateOutputPath="$run/obj/probe-caller/" -bl:"$run/probe-caller.binlog"
mkdir -p "$run/probe-caller"
cp "$run/build/probe-caller/ReadyDelegateContractsReferenceCaller.dll" "$run/probe-caller/"
"$runtime" "$run/build/prepare/Prepare.dll" "$probe_source" "$run/probe-caller/ReadyDelegateContractsReferenceCaller.dll" "$run/build/host/ReadyDelegateCandidateHost.dll" "$run/candidates" "$run/load-probe-inputs.json" >"$run/load-probe.sha.txt"
read -r probe_sha <"$run/load-probe.sha.txt"
for mode in unknown-default load-file other-alc direct-guard-stream no-default-wpf
 do
    probe_dll="$run/build/prepare/Prepare.dll"
    if [ "$mode" = no-default-wpf ]; then probe_dll="$run/candidates/WindowsBase.dll"; fi
    RPF_NEGATIVE_LOAD_MODE="$mode" RPF_NEGATIVE_ASSEMBLY_PATH="$probe_dll" COMPlus_ReadyToRun=0 "$runtime" "$run/build/host/ReadyDelegateCandidateHost.dll" "$run/load-probe-inputs.json" "$probe_sha" "$run/probe-evidence-$mode" >"$run/probe-$mode.stdout.txt" 2>"$run/probe-$mode.stderr.txt"
    control_status=$?
    printf '%s\n' "$control_status" >"$run/probe-$mode.exit.txt"
 done
```

Each managed-load probe must exit 2, with the actual global audit event retaining the unknown Default assembly, unknown LoadFile/other ALC, non-snapshot/unknown guarded load, or WPF in Default. The other-alc probe requests unload before final inventory; retained AssemblyLoad evidence must still reject it. A loader/runtime error before the relevant event is a failed setup, not proof of the requested audit gate. The external Prepare.dll is a real pinned root tool artifact used as an unlisted ordinary assembly, not a product dependency or product replacement.

The optional `direct-native` probe calls NativeLibrary.Load/Free on an absolute root-reviewed real native library path. Run only with root process-level native tracing, fresh evidence and retained library provenance. It may leave guardedAlcNativeRequestsObserved at zero; the fixture deliberately makes **no** host-rejection expectation. That demonstrates the counter's limited scope. Independent source/PE checks must reject unwanted selected-product native bodies/imports and independent runtime/native observation must determine process behavior. Do not describe either direct P/Invoke or this API as covered by the ALC override.

Additional root stress controls: retain a valid same-identity/MVID substitute, replace/restore candidate or manifest paths after capture during a long-running externally controlled replay, and verify only the initially SHA-pinned snapshots can execute; if a replacement persists the retained-path postcheck must fail. Repeat with a parent directory symlink before capture (must reject path components), unknown JSON fields, wrong owner full public key/signature/forwarder, and absent NoInlining/unused selected MemberRef controls. The snapshot API exposes no writable byte buffer; source inspection plus an independent root scheduling harness is required for the replace/restore race, not a claim based on a post-hash alone.
