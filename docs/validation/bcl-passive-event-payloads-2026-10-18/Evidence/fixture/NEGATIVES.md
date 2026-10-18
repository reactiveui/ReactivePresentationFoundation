# Root-only guard commands (not executed)

Use a successful reviewed base manifest; record each exit, stderr/stdout, fixture provenance and supplied manifest SHA. Source counts in README are expectations only. A rejection proves a gate only if its actual reason is the intended one.

```sh
"$sdk" build "$proposal/negative/NegativeControl.csproj" -c Release -o "$run/build/negative" -p:BaseIntermediateOutputPath="$run/obj/negative/" -bl:"$run/negative.binlog"
for control in manifest-sha file-sha mvid identity extra-file extra-directory wrong-member wrong-bcl-member
do
    attempt="$run/negative-$control"
    "$runtime" "$run/build/negative/NegativeControl.dll" "$run/root-inputs.json" "$control" "$attempt" >"$run/$control.supplied-sha.txt"
    read -r control_sha <"$run/$control.supplied-sha.txt"
    COMPlus_ReadyToRun=0 "$runtime" "$run/build/host/BclEventPayloadCandidateHost.dll" "$attempt/root-inputs.json" "$control_sha" "$attempt/evidence" >"$attempt/stdout.txt" 2>"$attempt/stderr.txt"
    control_status=$?
    printf '%s\n' "$control_status" >"$attempt/exit.txt"
done
```

Expected exit 2: manifest SHA; candidate binary SHA; MVID; full identity; surplus file/directory; actual selected MemberRef `get_PageNumber`→`get_FakeNumber`; actual BCL inherited MemberRef `get_Cancelled`→`get_Badcelled`. Wrong-member fixtures alter equal-length metadata strings, verify the resulting actual MemberRef and update caller SHA while retaining identity/MVID. Original normal caller is unchanged. Do not invoke this loop under shell errexit without explicit nonzero handling.

Run the tool's `unused-support` mode with `$run/build/negative/NegativeControl.dll` as fourth argument; it stages that real unused root tool as an explicitly pinned non-WPF candidate. Expected exit 2 at exact demanded support closure. Run `missing-support` only from a successful base with at least one actually demanded support pin; the tool removes one real support pin/DLL and expected failure is the unresolved dependency. Zero-support bases cannot demonstrate missing-support.

The inherited v3505 `negative/LoadProbe.inc` preserves the common 11-member/129-callback exercise and injects explicit load attempts in Run. For a separate source tree, copy caller, host **and prepare** source directories; insert the include immediately after `callbackCalls = 0;` using ordinary root editing, build only a separate caller, and prepare a separate seven-source-pin manifest. Never replace the normal caller DLL. All injected source and binary hashes/binlogs must be retained.

```sh
for mode in unknown-default load-file other-alc direct-guard-stream no-default-wpf
do
    probe_dll="$run/build/prepare/Prepare.dll"
    if [ "$mode" = no-default-wpf ]; then probe_dll="$run/candidates/PresentationFramework.dll"; fi
    RPF_NEGATIVE_LOAD_MODE="$mode" RPF_NEGATIVE_ASSEMBLY_PATH="$probe_dll" COMPlus_ReadyToRun=0 "$runtime" "$run/build/host/BclEventPayloadCandidateHost.dll" "$run/load-probe-inputs.json" "$probe_sha" "$run/probe-evidence-$mode" >"$run/probe-$mode.stdout.txt" 2>"$run/probe-$mode.stderr.txt"
    control_status=$?
    printf '%s\n' "$control_status" >"$run/probe-$mode.exit.txt"
done
```

Each managed-load mode must exit 2 with the relevant global audit event/reason retained: unknown Default tool, Assembly.LoadFile context, other collectible ALC even after requested unload, direct non-snapshot guarded load, WPF in Default. Loader error before the relevant event is a setup failure. An external real Prepare.dll is an unlisted root tool, never a fake product dependency.

Additional independent root controls: remove NoInlining from Exercise; emit an unused selected MemberRef; wrong full public key or forwarding selected types; forged BCL base; unknown JSON field; preexisting Default WPF; symlink in an input path. Retain the exact evidence for each. Snapshot race replacement/restore needs a reviewed external scheduling harness: only originally captured SHA-pinned bytes may execute; retained replacements must fail postchecks. Path postchecks alone do not prove executed-byte identity.

The optional `direct-native` include mode uses an absolute reviewed real native library with root process native tracing. It deliberately has no host-rejection expectation: GuardedContext's native counter can stay zero. Product source/PE native guards and independent process observation remain required; do not infer either from the scoped counter.
