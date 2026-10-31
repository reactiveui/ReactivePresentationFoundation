# Dispatcher legacy Invoke validation

This focused suite references the actual Release RPF WindowsBase DLL for the
`net10.0` and `net11.0` target frameworks.
Its eight tests cover all ten legacy overloads, argument packing and reference
identity, validation, owner/foreign scheduling, nested pumping, wrapped failures
and exception events, pending timeout/shutdown results, interrupted-wait cleanup,
modern timeout policy, and callbacks that execute beyond their start timeout.
See the [contract and limitations](../../docs/dispatcher-legacy-invoke.md).

The latest run for this change passed all eight tests on Windows for both target
frameworks. Its product and harness builds reported zero warnings and errors; the
metadata and coverage steps were not rerun. The earlier changed-source receipt reports
29/29 executable lines and 10/10 branches, both 100%. Its scope is the entire
`Dispatcher.LegacyInvoke.cs` file plus **all changed lines** in the modern
`Dispatcher.Invoke.cs` helper and both modern call sites, as listed in
[changed-lines.json](records/changed-lines.json). It does not measure the whole
Dispatcher. The earlier modern-only 43/43-line, 22/22-branch receipt predates
this helper extension and remains evidence for that earlier slice only.

The [metadata comparison](records/reference-metadata.txt) matches ten canonical
overloads against WindowsBase reference metadata 10.0.13, including parameter
names, `params`, and the six priority-first overloads' browsing attributes.
Explicit `NullableContextAttribute(0)` is normalized to the equivalent implicit
oblivious context; raw attribute/byte identity is not claimed. The official
managed runtime 10.0.12 could not exercise an active dispatcher on Linux because
`user32.dll` was unavailable. Behavioral results describe RPF, including null
timeout/abort results and wrapped dynamic failures. A throwaway native WPF probe
checked a subset of them, as recorded in the [contract and limitations](../../docs/dispatcher-legacy-invoke.md).

## Reproduce

From the repository root, with dependency assemblies already built:

```bash
bash validation/DispatcherLegacyInvoke/run.sh
```

The [script](run.sh) activates `/workspace/setup/activate.sh`, sets
`DOTNET_PROCESSOR_COUNT=2`, and runs the exact strict product, metadata, test,
and coverage commands. It deliberately uses `BuildProjectReferences=false`.
The metadata executable targets `net11.0`; the product and focused test target
`net10.0`. The script also builds/runs `validation/ChangedCodeCoverage` with
the explicit changed-lines manifest and records source, product DLL/PDB, test,
and test-output product DLL hashes.

Tracked evidence comprises the [coverage receipt](records/coverage-receipt.json),
[input hashes](records/inputs.sha256),
[reference hashes](records/reference-inputs.sha256),
[public contract evidence](records/public-contract-evidence.txt), metadata output,
manifest, and TUnit report. Raw Cobertura XML and build/test logs are local
generated outputs, not guaranteed tracked artifacts; rerun the script to obtain
them. No native active-dispatcher equivalence follows from these receipts.
