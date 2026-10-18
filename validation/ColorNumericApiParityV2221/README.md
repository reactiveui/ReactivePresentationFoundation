# Color numeric API parity fixture

This source-only public placement preserves the executed handwritten C#, projects and policy from `/tmp/color-numeric-fixture-v2221`. It tests actual product DLLs, never linked product source. The recorded root run passed **5/5 plain cases, 4/4 covered behavior cases and 1/1 restored closure case**. The restored case overlaps the plain closure check; these are not ten unique tests. Whole `src/RPF.PresentationCore/Color.cs` coverage (`changed-methods.json`, `ranges: null`) was **152/152 executable lines and 60/60 branches, 100% each**. Acceptance requires **at least 98% in both metrics**, source-bound to the final actual product DLL and matching PDB. Never narrow the denominator to selected methods or test code.

Executed receipts are `/tmp/color-numeric-v2227-plain`, `/tmp/color-numeric-v2227-covered`, `/tmp/color-numeric-v2227-restored-closure`, `/tmp/color-numeric-v2227-coverage-receipt.json` and `/tmp/color-numeric-v2227-focused-build.log`. This placement itself performs no new execution and includes no generated binaries or receipts. The actor was `/tmp/recovery-v2220-actor`; retained source was `/tmp/recovery-v2220-sources`.

The separate plain closure guard owns sealed byte checks for eight physical assemblies. Covered behavior excludes ActorClosureTests because instrumentation changes bytes. Preserve recursive DLL/PDB hashes before coverage, restore the original product closure afterward, and verify the restored closure separately. The eight-entry CANDIDATE-SHA256SUMS pins DLLs only; independently inventory matching PDBs and satellites. The build requires the eight physical DLLs, manifest and PresentationCore.pdb, and copies candidate DLL/PDB/deps files recursively. No package/source fallback is evidence for this actual-DLL fixture.

## Reproduction

Use the root-selected dotnet host with SDK `11.0.100-rc.2.26504.105`, runtime `10.0.13`, roll-forward disabled, on Linux x64. Run from this directory so global.json applies. Supply absolute paths to a sealed candidate and both independently frozen CSVs before running. Build and freeze the oracles before candidate tests; see [SourceOracle](SourceOracle/README.md). Numeric CSV has 1,760 rows and 33 fields, SHA-256 `d0dc5fa4720c4c5954d24642f06f4f05ef32b77cd55cd69a8bb2440b181d4e84`; core CSV has 1,056 vectors, SHA-256 `89fda10d089205eba640a284c2b50521ddbcafe9e756b3a658b263e42b3bc8a8`. The strict readers verify the pinned raw bytes and complete matrix, input keys and outputs. Vectors.cs contains input descriptors, not expected results.

```bash
: "${DOTNET:?absolute pinned dotnet host}"
: "${CANDIDATE_DIR:?absolute sealed actor directory}"
: "${COLOR_VALUE_ORACLE_CSV:?absolute frozen core CSV}"
: "${COLOR_VALUE_ORACLE_SHA256:?frozen core SHA256}"
: "${COLOR_NUMERIC_ORACLE_CSV:?absolute frozen numeric CSV}"
: "${COLOR_NUMERIC_ORACLE_SHA256:?frozen numeric SHA256}"
export COLOR_VALUE_ORACLE_CSV COLOR_VALUE_ORACLE_SHA256 COLOR_NUMERIC_ORACLE_CSV COLOR_NUMERIC_ORACLE_SHA256
"$DOTNET" build FocusedTests/FocusedTests.csproj -c Release -r linux-x64 -p:CandidateDir="$CANDIDATE_DIR"
"$DOTNET" FocusedTests/bin/Release/net10.0/linux-x64/FocusedTests.dll --results-directory "$PWD/results/plain"
"$DOTNET" FocusedTests/bin/Release/net10.0/linux-x64/FocusedTests.dll --treenode-filter '/*/*/(!ActorClosureTests)/*' --coverage --coverage-output-format cobertura --coverage-settings "$PWD/coverage-settings.xml" --results-directory "$PWD/results/coverage"
# Restore the uninstrumented DLL/PDB closure before the final guard.
"$DOTNET" FocusedTests/bin/Release/net10.0/linux-x64/FocusedTests.dll --treenode-filter '/*/*/ActorClosureTests/*' --results-directory "$PWD/results/restored-closure"
```

Independently require both whole-file coverage gates and complete source/PDB binding; a passing runner alone does not enforce those gates. Retain command lines, toolchain, exit codes, logs, loaded paths/hashes, report and closure manifests.

[OfficialCaller](OfficialCaller/README.md) supplies separate genuine-reference compilation and 145 literal-check replay evidence. [CoreOracle](CoreOracle) contains the earlier core oracle compile inputs. The numeric oracle executes extracted upstream context-null source plus unchanged FloatUtil on Linux, not Microsoft Windows WPF. NaN/infinity/signed-zero and unchecked alpha casts describe this runtime/architecture. ICC, native rendering, complete Color metadata/type attributes and whole-framework or Windows runtime parity remain outside scope. SOURCE-SHA256SUMS inventories this public placement and excludes itself.
