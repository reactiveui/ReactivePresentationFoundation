# ColorConverter actual-DLL parity fixture

Source-only public placement of the executed handwritten C#, projects, package policy and whole-file scope from `/tmp/color-converter-fixture-v2254`, including the corrected alpha-127 literal and latest strict converter CSV reader. The root's final actor is `/tmp/recovery-v2263-actor`; fixture build and execution evidence is the v2266 cohort (`/tmp/color-converter-v2266-focused-build.log`, plain/covered/restored-closure directories, and coverage receipt). Recorded results: **20/20 plain cases, 19/19 covered behavior cases, 1/1 restored closure check**. The restored closure check repeats the plain closure case.

Whole-file coverage is **255/255 executable lines and 147/147 branches (100% each)**: ColorConverter **15/15 lines, 16/16 branches**; ColorParser including nested Tokens **88/88 lines, 71/71 branches**; Color **152/152 lines, 60/60 branches**. Require at least 98% lines AND branches for each whole file selected by `changed-methods.json` (`ranges: null`); runner success alone does not enforce the gate. The canonical coverage-settings.xml is byte-identical to TemplateAttributesParityV924 (SHA256 `7c0e9006b7c2fb2b95cd4bc1cda009e7bc8728c514ef895b78cfdabca7106079`). Coverage excludes the physical ActorClosureTests case because instrumentation changes product bytes; restore the sealed uninstrumented DLL/PDB closure and run that check separately. Preserve DLL/PDB/satellite inventories before coverage.

This placement includes no binaries, outputs, frozen CSVs or execution receipts and has not itself been built or executed. Projects and source are unchanged copies; publication does not establish execution of the relocated layout. Product types are loaded from the eight sealed physical candidate DLLs; no product source is linked into the fixture. CandidateDir must contain the exact eight-entry CANDIDATE-SHA256SUMS and matching PresentationCore.pdb. See the project for physical closure requirements.

## Reproduction

Use SDK **11.0.100-rc.2.26504.105**, runtime **10.0.13**, Linux x64, roll-forward disabled. Run from this directory. Before candidate execution independently build and freeze all three external CSVs; strict readers require both absolute file paths and pinned hashes, and verify full input matrices and outcome fields.

| Required path variable | Required SHA256 variable | Rows / fields | Frozen SHA256 |
| --- | --- | --- | --- |
| COLOR_VALUE_ORACLE_CSV | COLOR_VALUE_ORACLE_SHA256 | 1,056 / core schema | `89fda10d089205eba640a284c2b50521ddbcafe9e756b3a658b263e42b3bc8a8` |
| COLOR_NUMERIC_ORACLE_CSV | COLOR_NUMERIC_ORACLE_SHA256 | 1,760 / 33 | `d0dc5fa4720c4c5954d24642f06f4f05ef32b77cd55cd69a8bb2440b181d4e84` |
| COLOR_CONVERTER_ORACLE_CSV | COLOR_CONVERTER_ORACLE_SHA256 | 7,207 / 18 | `222e51c63b0e2f1e6a03dcee1faca7954879a58f158a3aa7b6cecb3bea30c986` |

Export all six variables and set DOTNET to the absolute pinned dotnet host and CANDIDATE_DIR to an absolute sealed actor directory:

```bash
"$DOTNET" build FocusedTests/FocusedTests.csproj -c Release -r linux-x64 -p:CandidateDir="$CANDIDATE_DIR"
"$DOTNET" FocusedTests/bin/Release/net10.0/linux-x64/FocusedTests.dll --results-directory "$PWD/results/plain"
"$DOTNET" FocusedTests/bin/Release/net10.0/linux-x64/FocusedTests.dll --treenode-filter '/*/*/(!ActorClosureTests)/*' --coverage --coverage-output-format cobertura --coverage-settings "$PWD/coverage-settings.xml" --results-directory "$PWD/results/coverage"
# Restore the sealed uninstrumented DLL/PDB closure before the physical guard.
"$DOTNET" FocusedTests/bin/Release/net10.0/linux-x64/FocusedTests.dll --treenode-filter '/*/*/ActorClosureTests/*' --results-directory "$PWD/results/restored-closure"
```

The converter reader validates RFC4180 syntax, exact 18-column header, raw-byte hash, all canonical input keys and unique IDs; checks bytes, exact Single bits (NaN class only), provenance via public formatting, full formatted JSON and exact exception type/argument; and restores ambient culture. Canonical input-only vectors never compute expected outputs through candidate code. Fixed canonical color and output literals supplement frozen comparisons.

[OfficialCaller](OfficialCaller/README.md) contains the genuine SDK public consumer and full contextual-reflection host needed for plug-in discovery. [CompilerNegatives](CompilerNegatives/README.md) records the three observed source-binding rejections. [SourceOracle](SourceOracle/README.md) contains the actual eight compiled converter oracle C# inputs and project, with retained provenance, schema and licenses. [CoreOracle](CoreOracle) and [NumericOracle](NumericOracle/README.md) preserve accepted earlier source-only oracle inputs. NumericOracle's ORIGINAL-PRIVATE-SOURCE-SHA256.txt is explicitly historical and unchanged; it is not a current placement manifest. SOURCE-SHA256SUMS is the fresh inventory of every member except itself, including nested licenses.

Oracle execution observes extracted upstream context-null C# on Linux, not Microsoft Windows WPF runtime execution. ContextColor ICC handling is explicitly unsupported/excluded; no native rendering, Windows execution, full framework or unrestricted Color parity claim is made. Complete actor/source/PDB binding and metadata validation remain separate evidence gates.
