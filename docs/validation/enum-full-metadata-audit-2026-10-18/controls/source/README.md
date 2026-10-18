# Source-only actual compiled enum controls v3510

Not built, executed, syntax-checked, or accepted here. Root alone builds and runs. All authored files are private to this directory. Root reported build3509 success followed by a retained all-extraction bootstrap failure in3511; this harness must use the final rebuilt actual tool after the pinned System.Runtime full-identity bootstrap correction (currently build3513), and records its actual DLL SHA256. No result from those other runs is claimed here.

The harness loads the actual compiled tool through reflection and invokes its existing `PinnedMetadataProfile.Read`, `ValidateActors`, frozen `FullMetadata.Run(extract-profile)`, `Program.Constants`, `Program.Differences`, and `FullMetadata.Run(compare)` methods. It does not link copies of those methods or synthesize comparator JSON. Each case runs in a fresh child process, isolating the actual static image/profile caches. The build copies the exact source-pinned authority to the harness output because the actual helper intentionally uses `AppContext.BaseDirectory`.

Expected root commands, using the existing bounded runner if desired:

```sh
/workspace/toolchains/dotnet/dotnet build /workspace/scratch/enum-audit-controls-v3510/EnumAuditControls.csproj -c Release --artifacts-path /tmp/enum-audit-controls-build-v3510 --disable-build-servers -nr:false -m:1 -p:UseSharedCompilation=false -p:ChecksumAlgorithm=SHA256 -warnaserror
/workspace/toolchains/dotnet/dotnet /tmp/enum-audit-controls-build-v3510/bin/EnumAuditControls/release/EnumAuditControls.dll verify /tmp/enum-full-audit-build-v3513/bin/EnumAudit/release/EnumAudit.dll /workspace/scratch/enum-full-metadata-plan-v3497/inputs/targets.tsv 4fced4d51e324e134c7e86385ad2c7dcb322a16aeeac98c0f65454f137e1751d /workspace/scratch/enum-full-metadata-plan-v3497/inputs/candidate.tsv 06d7552545e364387e7985e0fe9720993a66aa5ce8ca14b355a7257097a3decf /workspace/scratch/enum-full-metadata-plan-v3497/inputs/reference.tsv 365dd43368c410344f07785b8f81d7a07e139e71fcd7d56343c52443e4bcca12 /workspace/scratch/enum-full-metadata-plan-v3497/inputs/runtime.tsv 4ea2a1db30e6e4b26d2a51b5111932ca85ae479289b00195e7b6d4bd0adeb2f4 /tmp/enum-audit-controls-results-v3510
```

Expected gate: verifier exit0, two narrow baselines, eleven metadata mutants, three explicitly separate structured preflight exceptions. Any extraction exception, incorrect exception, missing raw JSON/error artifact, wrong difference result, failed worker, or timeout fails verification. Those are expectations only. The producer/check/worker work is one invocation; no generated fixture is executed as managed code. Per-case `case.json`, captured stdout/stderr, actual extraction JSON, actual Constant supplements, actual comparator JSON, actual combined differences and `result.json` are retained; final `summary.json` records exact input hashes, actual tool/harness hashes and limits. On failure the final summary need not exist; retain all partial files and worker logs.

Expected cases:

| Case | Actual path exercised / expected outcome |
| --- | --- |
| real-baseline | Real current candidate DispatcherPriority extracted twice and compared with itself; zero differences |
| generated-baseline | Independently emitted same-identity enum fixture compared with identical generated baseline; zero differences |
| literal-value | Public One numeric value1 becomes99; actual semantic+Constant difference |
| storage-code | One Constant row Int32/blob01000000 becomes Int64/blob0100000000000000, while enum backing/signature/value text stay unchanged; semantic comparator equal, actual Constant+Differences reject |
| underlying-type | value__ becomes Int64; all literal Constant storage changes to matching Int64 while numeric values remain unchanged; real semantic+Constant difference |
| extra-field / missing-field | Adds Extra / removes One; actual extraction and array cardinality difference |
| type-flags / field-flags | Adds BeforeFieldInit / changes One visibility Public to Family |
| type-attribute | Removes FlagsAttribute |
| private-flags / private-attribute / private-type | Hidden private declared literal respectively becomes Public, loses ObsoleteAttribute, or changes field signature from owning enum to Int32; must reach real full field extractor |
| reduced-core | Removes one actual candidate core row, recomputes manifest CLI SHA; actual Main must throw exact core-authority InvalidDataException before output creation |
| reference-authority | Copies one genuine reference primary unchanged to a different canonical physical path, recomputes manifest CLI SHA; actual Main must throw exact reference-membership InvalidDataException |
| targets-authority | Replaces310 targets with one valid target, recomputes CLI SHA; actual Main must throw exact retained-target-authority InvalidDataException |

PEReader fixture checks independently assert full AssemblyDef name/version/culture/flags/hash algorithm/full key and MVID, selected enum field set, backing signature, representative Constant type/blob, type/field flags and type/private-field attribute counts. Metadata fixtures retain full original WindowsBase identity and MVID but have synthetic contents and invalidated original strong-name signatures; no signing or API-parity claim follows. Every candidate fixture manifest retains all17 primary owner names, two absent rows, five original support rows and all167 exact original core rows; only selected WindowsBase physical path/hash changes. Official reference and runtime manifests remain untouched outside the explicit reference-authority negative control. Actual Read+ValidateActors runs for both expected and mutated actors before extraction.

Scope is **one target, actual compiled extraction/comparison helpers**. Narrow baselines compare each actor with itself; they do not compare the generated fixture with genuine APIs and do not establish full310 batch acceptance, reference/runtime parity, assembly-wide completeness, Windows behavior, race replacement resistance, unsupported-dependency rejection, new product coverage, or strong-name validity. The exact310 target authority is retained in all metadata controls; bypassing the310 loop here is intentional and disclosed. Preflight exceptions are structured expected rejection evidence and **never metadata-difference evidence**. Root must inspect actual raw difference paths and separately complete its full batch audit. Further changes to private method names/shapes require source review and a rebuild of this harness.
