# XmlnsDictionary parity evidence

This record documents actual-DLL validation of `System.Windows.Markup.XmlnsDictionary` on 2026-10-16. The implementation source is pinned at SHA-256 `f7c988cb145652f4f8f6a4473e0e78d3c2be83cb1277dac85b9b2df489114f3d`. The worker run is `records/worker-actual-v55b-v1`; independent root validation is recorded separately under `records/root-actual-v55b-v1`.

## Result

- The worker actual-DLL run passed all six focused tests. The genuine public Desktop 10.0.12 oracle supplied 321 result rows, compared against the candidate.
- The independent root actual-DLL run also passed all six focused tests against the same 321-row genuine oracle.
- Full public, protected, explicit-interface, nullable-reference, and constructor-aware canonical metadata comparison passed against the .NET 10.0.13 reference pack.
- The complete changed source file passed coverage: 131/131 executable lines and 78/78 branches (100%). The gate was applied to the whole source file, not a selected range.
- Prelaunch actor and canonical caller checks pinned source hashes and assembly identities (including MVIDs and runtime paths where applicable). Post-run restoration reports `restored: true` and `manifestUnchanged: true` for the 145-file recursive DLL/PDB pin set.
- The comparison exercises namespace lookup and reverse lookup, nested scopes, indexers and `IDictionary`, `IXamlNamespaceResolver.GetNamespacePrefixes`, protected enumeration, sealing and copy behavior, and the historical count, snapshot, and copy-to behavior described in the [API notes](../../docs/xmlns-dictionary.md).

The two actual-DLL records are independent runs against their pinned actor and caller. The initial PF55 attempt had a callback-qualification failure; that provenance is retained as a failure and is not counted among the passing six-test runs.

The reference oracle is a genuine public managed assembly. Runtime comparison ran on .NET 10.0.12; metadata comparison used the .NET 10.0.13 reference pack. These records make no native-platform claim and do not establish XAML parser, loader, or end-to-end markup integration.

## Retained evidence

All paths below are relative to this directory.

- `records/worker-actual-v55b-v1/worker-receipt.json` summarizes the worker actual-DLL result, test count, oracle rows, and source-wide coverage totals.
- `records/worker-actual-v55b-v1/genuine-oracle.json`, `observations.json`, and `observations.json.gz` retain the oracle output, candidate observations, and compressed observations.
- `records/worker-actual-v55b-v1/metadata.json` and `full-metadata-comparison.txt` retain the selected declaration snapshot and full passing metadata comparison.
- `records/worker-actual-v55b-v1/genuine-runtime-identity.json`, `actual-manifest.json`, `prelaunch-freeze-check.txt`, `source-freeze-check.txt`, and `actual-restoration.json` retain oracle identity, actor/caller pins, freeze checks, and restoration evidence. The manifest records the DLL/PDB paths, hashes, and available MVIDs; the restoration result confirms the recursive pin set was restored without manifest changes.
- `records/worker-actual-v55b-v1/focused-build.txt`, `focused-test.txt`, and `run.log.gz` retain build, six-test execution, and the compressed raw run log.
- `records/root-actual-v55b-v1/` retains the independent root oracle output, caller and actor identity, full metadata comparison, test run, compressed raw outputs, source freeze checks, and restoration evidence.
- `records/worker-actual-v55b-v1/coverage-gate.txt`, `coverage-receipt.json`, and `coverage.cobertura.xml.gz` retain the coverage decision, source-bound line/branch receipt, and compressed raw Cobertura report. The gate covers the entire changed DLL source file.
- `guidance/XmlnsDictionary.cs.txt`, `guidance/LICENSE.TXT`, and `guidance/provenance.txt` retain the upstream WPF source, MIT license guidance, source URLs, and SHA-256 hashes. The implementation header also identifies the .NET Foundation WPF source as the origin of portions of the implementation.

The focused runner and genuine caller/oracle sources are retained under `Launcher/`, `FocusedTests/`, `Genuine/`, `Oracle/`, and `Metadata/`. `run-focused.sh` records the build, execution, freeze-check, coverage-gate, and `gzip` commands used for the worker workflow. The `run.log.gz`, `observations.json.gz`, and `coverage.cobertura.xml.gz` artifacts preserve compressed raw execution output, candidate rows, and Cobertura data. Existing logs and artifacts document the recorded runs; replay is not needed to interpret them.
