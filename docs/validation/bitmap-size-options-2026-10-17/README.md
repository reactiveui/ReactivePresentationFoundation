# BitmapSizeOptions: selected implementation evidence, 2026-10-17

This capsule supports bounded acceptance of the new `BitmapSizeOptions` API in the selected .NET 10 actor. It establishes exact declared metadata and cross-platform behavior with one explicitly scoped newline projection. It does not establish raw 304/304 behavior parity, execution of RPF on Windows, or whole-platform certification. The actor includes other pending changes.

[evidence.tar.xz](evidence.tar.xz) contains the retained records and selected actor; [evidence.sha256](evidence.sha256) checks the archive. Extract to an empty directory and verify the internal `SHA256SUMS` with `sha256sum --check SHA256SUMS`. Recorded absolute paths describe the original runs and are not portable commands.

## Results and boundaries

| Evidence | Result | Boundary |
| --- | --- | --- |
| Full declared public/protected metadata | Raw exact and semantic agreement | Official reference versus selected product; effective nullability retained |
| Metadata controls | One whitespace positive and five negative controls pass their expected outcomes | Flags, protected member, parameter, return type, and nullability mutations |
| Availability corpus | Five cases exact | Genuine captured Windows outputs versus selected Linux actor |
| Behavior corpus | 304 cases pass explicit platform projection | Only CoreLib `ArgumentOutOfRangeException` message CRLF-to-LF; strict raw comparison fails and is retained |
| Focused tests | Five pass on .NET 10.0.13 | Direct C# process-launch receipt, JSON, HTML and raw Cobertura retained |
| Selected-file coverage on .NET 10.0.13 | 22/22 executable lines and 4/4 branches, 100% | Whole selected source file; non-executable lines excluded |
| Final portable PDB source verification | All 367 document hashes verified; source copies retained | Selected final actor PDB, not an earlier producer |
| Selected-source builds | net8.0, net9.0, net10.0 and net11.0 pass with zero warnings/errors | Build evidence only; runtime behavior acceptance remains the selected .NET 10 actor |
| Resource host controls | Real satellite positive and guarded missing/wrong identity controls pass | Missing French full-matrix fallback guard also retained |
| Final end-to-end replay | Overall exit zero with explicit platform mode | Strict comparison retained separately with normal exit one and JSON diagnostic |

Every other compared field remains exact, including exception `Source`, parameter name, actual value, and localized rotation messages. Comparator controls reject changes to those fields and reject rotation-message newline changes. The type is public, nonsealed, privately constructed, and exposes four getter-only properties and five factories (thirteen flattened API entries). The final source disables nullable annotations to match the genuine metadata, preserves public implementation flags without `NoInlining`, and uses a private `DoesNotReturn` invalid-rotation helper with neutral/French/Turkish resources.

## Capsule map

- `replay-final/`: final V909 end-to-end recipe records: exact full metadata, focused tests and coverage gates, exact availability, strict exit one and diagnostic, explicit projected success, and post-run input integrity. The runner binaries are omitted because the selected actor is already retained.
- `builds/`: successful selected-source builds for net8.0, net9.0, net10.0 and net11.0, each reporting zero warnings/errors.
- `actor/`: actual final V887 .NET 10 actor, including DLL/PDB and French/Turkish satellites. `provenance/actor-before.sha256` identifies the original actor paths.
- `selected-source/`: the selected implementation and three resource files, byte-for-byte copies.
- `full-metadata/`: official reference, final product, exact comparison, original pre-nullability-fix failure, tool build logs, positive/negative control records, and direct C# launcher receipts proving actual child exit codes (zero for the positive; one for each negative). The pre-fix records are historical failures, not accepted final metadata.
- `runtime-10.0.13/`: availability and behavior host JSON, raw-strict failure and exit, explicit platform comparison, direct-launch receipt/stdout/stderr, test JSON/HTML/Cobertura, selected-file coverage gate, final thirteen-entry metadata receipt, all 367 verified PDB document source copies, and post-run actor integrity check.
- `native/`: only the genuine captured `availability.raw.json` and `run.raw.json`, unchanged. The original upload ZIP and full capture review remain in the [Windows capture capsule](../bitmap-windows-capture-2026-10-17/README.md); they are not duplicated here.
- `host-controls/` and `comparator-controls-final.log`: real satellite failures, fallback guard, and strict/projection mutation checks.
- `provenance/GenuineCaller/` and `provenance/CallerHost/`: preserved historical caller and host sources; the original V552 host cannot load the product satellites. The revised host lives in the current V831 harness. Caller source equality does not imply Windows/Linux caller binary equality.
- `provenance/runtime13-v894-before.sha256`: isolated .NET 10.0.13 runtime inventory. The runtime came from cached official packs; existing SDK installations were not modified.
- `historical/`: V901 strict comparator abort (134) and unexplained outer exit one retained separately from the final successful V909 run; bounded earlier English/French resource failure and .NET 10.0.12 focused-test/coverage receipts. The latter reports 22/22 executable lines and 4/4 branches; it is a separate runtime cohort. Earlier inline-throw coverage used a 24-line denominator, so those counts must not be conflated.

## Provenance and acceptance limits

The [independent Windows review](../../windows-bitmap-capture.md) verified the supplied ZIP, original compiler inputs and all 206 official compiler references. That capture used Windows .NET runtime 10.0.13, Core reference pack 10.0.12, and Windows Desktop reference pack 10.0.13. No native uploaded DLL was executed in this implementation review. The Linux caller was compiled against official references; the native build embeds the same unchanged caller source, not an asserted identical caller binary.

The historical capture receipt and thirteen HOLD rows are preserved. Exact metadata plus the explicitly bounded platform comparison support this API's present acceptance boundary; they do not unconditionally close a raw-behavior HOLD gate. A Windows product replay would provide stronger direct evidence. The V883 offline checker is prepared, with no claim here that it was built or run.

The [harness README](../../../validation/BitmapSizeOptionsImplementationV831/README.md) explains strict replay and its runtime prerequisites. Resource, metadata, coverage and behavior checks apply to their recorded selected artifacts, not unrelated APIs or all supported runtime combinations.
