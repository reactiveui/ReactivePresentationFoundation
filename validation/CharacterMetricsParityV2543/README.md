# CharacterMetrics source validation packet

This packet selects the unchanged source of the executed v2493 actual-DLL fixture and v2500 genuine SDK caller/host. The suggested repository destination is `validation/CharacterMetricsParityV2543`. This relocated layout has not itself been built or executed. Product C# is external to the test project; canonical C# in `evidence/` is retained evidence and is never compiled by the fixture.

Root-recorded runs against `/tmp/recovery-v2543-actor` passed nine plain methods (eight CharacterMetrics methods and one actor closure method), eight covered CharacterMetrics methods, a restored one-method closure check, and the frozen genuine SDK caller's 140 checks. Whole-file coverage for both executable product files was 125/125 lines and 54/54 branches. Complete public/protected raw metadata compared equal, including 470 rejected leaf mutations and 234 rejected cardinality mutations. The source-only evidence archive retains the original bounded receipts, commands, stdout/stderr, metadata, coverage, restored hashes, source/PDB identities, and control logs. These measurements belong to the original executed paths and recorded bytes.

`changed-methods.json` selects both complete executable C# files with `ranges:null`. `non-executable-selection.json` separately selects fourteen resource data files with 98 diagnostic entries. Resource data has no executable line or branch denominator. The nested seven-value FieldIndex enum remains inside the selected CharacterMetrics.cs file. Require root's actual resource evidence before the final seal; the selection document alone establishes no compiled-resource result.

Root-only fixture commands, after preparing a coherent actual DLL/PDB cohort and its exact eight-entry `CANDIDATE-SHA256SUMS`:

```bash
"$DOTNET" build FocusedTests/FocusedTests.csproj -c Release -p:CandidateDir="$CANDIDATE_DIR"
"$RUNTIME" FocusedTests/bin/Release/net10.0/FocusedTests.dll --results-directory "$PWD/results/plain"
"$RUNTIME" FocusedTests/bin/Release/net10.0/FocusedTests.dll --treenode-filter '/*/*/CharacterMetricsTests/*' --coverage --coverage-settings "$PWD/coverage-settings.xml" --coverage-output-format cobertura --results-directory "$PWD/results/coverage"
# Restore and hash-check every original instrumented DLL/PDB before checking closure.
"$RUNTIME" FocusedTests/bin/Release/net10.0/FocusedTests.dll --treenode-filter '/*/*/ActorClosureTests/*' --results-directory "$PWD/results/restored"
```

The pinned SDK is 11.0.100-rc.2.26504.105 and target runtime is .NET 10.0.13. The caller builds only against the four pinned Microsoft.WindowsDesktop.App.Ref 10.0.13 assemblies selected by `Caller/OfficialReferences.props`; replay uses the frozen caller identity retained in the evidence archive. Source alone cannot recreate an old binary hash after a changed build environment. `Caller/run-closure-controls.sh` mutates only copied private actor directories and is retained for root review. Historical failed builds remain in the archive as failures.

Canonical source, original resource translations, MIT license, release linkage, full genuine metadata and independent reference declarations are retained in `evidence/`; its provenance gives release v10.0.13 and commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d. Public packet hashes are in `SOURCE-SHA256SUMS`. There are no product binaries or executable product substitutions here. This evidence establishes bounded portable managed checks, not Microsoft Windows runtime execution, native rendering parity, full behavioral parity, publication or acceptance.
