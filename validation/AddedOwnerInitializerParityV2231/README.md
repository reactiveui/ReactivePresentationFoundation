# Added-owner initialization parity fixture

This source-only fixture validates actual product assemblies, using physical DLL
references rather than linked product sources. The matching [dated record](../../docs/validation/dependency-property-added-owner-integration-2026-10-18/README.md)
retains root's v2231 execution: 20/20 plain, 19/19 covered, 1/1 restored closure;
138/138 reported source lines and 12/12 source branches in the PE/PDB-selected
initialization scope. Those are recorded-cohort results; reruns need fresh receipts.

The original twelve consumer behavior/validation cases and actor guard are retained.
AddedOwnerMetadataTests is byte-identical to the current main test source. Two
alignment-validator cases, a Control template Foreground case and two selected
Name tests complete the cohort; the Name wrapper preserves every original
assertion for Run metadata/defaults and style/local-clear restoration. The template
and consumer tests install deterministic text measurement and restore it afterward.

Set CandidateDir to a fresh verified actor with the exact eight-entry
CANDIDATE-SHA256SUMS, six product DLL/PDB pairs, dependencies and satellites. Build
with the retained root SDK/package policy and .NET 10.0.13 runtime:

```sh
dotnet build FocusedTests/FocusedTests.csproj -c Release -r linux-x64 -p:CandidateDir="$ACTOR" --disable-build-servers -nr:false -m:1 -p:UseSharedCompilation=false
```

Run all 20 plain cases before instrumenting. Recursively back up and hash every DLL
and PDB in the runner output outside that tree. Run coverage selecting
`/*/*/(!ActorClosureTests)/*` with `--coverage --coverage-output-format cobertura
--coverage-settings "$PWD/coverage-settings.xml"`. ActorClosureTests is the sole
excluded class. Restore and hash-verify every recursive original DLL/PDB, then run
only `/*/*/ActorClosureTests/*`. Keep actual bounded receipts and all raw logs.

The retained scope-tool source identifies complete product initializers and their
generated validators using actual PE/PDB identities. `changed-methods.json` is its
coverage-tool-compatible output for the recorded actor. Rederive it for changed
assemblies; do not reuse method IDs, source hashes or coverage denominators.
Selection includes four complete .cctor methods across six partial source files,
the TextElement FontSize validator and both Control alignment validators. Count
FCE once. Require at least 98% reported executable source-line and branch coverage.
Hidden points and branches without independent source anchors preclude a claim of
complete IL execution coverage. The audit semantic descriptor is context only.

Coverage settings match the executed fixture and TemplateAttributes fixture byte
for byte. Full product source/PDB closure and tool inventories are retained once
in the dated archive. Canonical source comparison supports FCE Name=false and
Control Inherits; no Windows WPF runtime, numerical Color behavior, whole-suite,
or full dependency-property/binding/layout/rendering claim follows from this fixture.
