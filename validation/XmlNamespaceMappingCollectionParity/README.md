# XmlNamespaceMappingCollection parity evidence

This record documents the root validation of `System.Windows.Data.XmlNamespaceMappingCollection` and its internal `IAddChildInternal` marker. The accepted run is `records/root-v26`.

## Result

- The runnable genuine managed corpus contains 409 exact parity cases: 358 original cases and 51 additional inheritance cases. The complete 422-row corpus also retains 13 official `PresentationCore` native interface-dispatch failures as blocked outcomes; those are not counted as genuine equalities. Eleven blocked interface cases are checked against genuine protected-hook outcomes; two additional assertions check actual override dispatch.
- Four focused tests passed. They cover the canonical public caller, inheritance behavior, selected metadata, and runtime identity. The genuine reference is the managed public oracle; the identity receipt confirms that the pinned oracle and canonical caller assemblies were the assemblies loaded at runtime.
- The full public/protected metadata comparison passed with constructor-aware signatures, parameter names, flags and nullable metadata. Internal `IAddChildInternal` metadata and actual `PresentationCore` ownership were checked separately. The marker PE/PDB audit found zero methods and zero executable sequence points, so coverage is not applicable to that declaration-only marker.
- The collection source passed its focused coverage gate: 50/50 executable lines and 26/26 branches (100%).
- The `root-v26` post-run restoration reports `restored: true` and `manifestUnchanged: true` across the captured product, caller and runner inputs, including nested runner resource files. The source freeze receipts bind the tested collection, marker, mapping type and canonical caller source to the run.
- Validation compares managed behavior on Linux for frozen binaries. It does not establish XAML parser integration, Windows rendering or native interface dispatch.

The historical `worker-v25` run is superseded: its known `Count` and `Clear` defects are preserved as historical evidence, not accepted behavior. The accepted `root-v26` run includes those cases in its corrected coverage.

## Retained evidence

All paths below are relative to this directory.

- `records/root-v26/genuine-oracle.json`, `records/root-v26/observations.json`, `records/root-v26/observations.json.gz` and `records/root-v26/observations.json.scope.json`: oracle results, candidate results, compact candidate results and scope details.
- `records/root-v26/genuine-inheritance-oracle.json`, `records/root-v26/observations.json.inheritance.json` and `records/root-v26/genuine-inheritance-runtime-identity.json`: additional genuine inheritance outcomes and the corresponding runtime identity receipt.
- `records/root-v26/metadata.json` and `records/root-v26/full-metadata-comparison.txt`: selected declaration metadata and the passing public/protected comparison.
- `records/root-v26/marker-zero-executable-proof.json`: PE/PDB inspection establishing marker ownership and the absence of executable methods and sequence points.
- `records/root-v26/actual-manifest.json`, `records/root-v26/actual-restoration.json`, `records/root-v26/prelaunch-freeze-check.txt`, `records/root-v26/source-freeze-check.txt`, `records/root-v26/genuine-runtime-identity.json` and `records/root-v26/genuine-inheritance-runtime-identity.json`: frozen runtime identities, prelaunch checks, loaded runtime identities and post-run restoration.
- `records/root-v26/focused-build.txt`, `records/root-v26/focused-test.txt`, `records/root-v26/Launcher-build.txt`, `records/root-v26/Oracle-build.txt` and `records/root-v26/Metadata-build.txt`: build and test receipts for the accepted run.
- `records/root-v26/coverage-gate.txt`, `records/root-v26/coverage-receipt.json` and `records/root-v26/coverage.cobertura.xml.gz`: source-bound line and branch gate, receipt and compressed report.
- `records/root-v26/run.log.gz`: compressed full run log.

The canonical genuine caller and inheritance caller are under `Genuine/` and `InheritanceProbe/`. The record preserves official native dispatch failures instead of treating them as managed oracle equality.
