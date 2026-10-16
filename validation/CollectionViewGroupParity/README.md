# CollectionViewGroup parity evidence

This record documents the accepted root validation of
`System.Windows.Data.CollectionViewGroup`. The final candidate is the frozen
source at SHA-256
`89571142bec36f0ed69dc0a522dcdd13c331ce1d296d409631afb851cf54bc29`.
The final product build completed with 0 warnings and 0 errors in 55.06 seconds.

## Result

- Both the worker-v42 and root-v42 focused acceptance runs passed: 2/2 tests,
  with exact equality over 224 genuine public-oracle observations. The oracle
  pins the reference and caller assemblies by SHA-256 and MVID. The genuine managed PresentationFramework runtime is version 10.0.12.
  Metadata is checked separately against the WindowsDesktop 10.0.13
  reference pack; reference assemblies are never executed.
- Full actual-assembly metadata comparison passed for all 18 canonical rows.
  The comparison includes the protected virtual `PropertyChanged` event and
  explicit `INotifyPropertyChanged.PropertyChanged` accessors.
- Unfiltered coverage of the entire `CollectionViewGroup.cs` file passed:
  18/18 executable lines and 2/2 branches (100%, against a 98% minimum).
- Prelaunch and post-run source freeze checks passed. Actor and caller
  restoration records are retained with the root run.

The accepted behavior includes identity-preserving group names; a stable
read-only observable `Items` view over protected mutable items; an independently
maintained `ItemCount`; notification on every protected count assignment,
including unchanged and negative values; and virtual protected event
subscription semantics. `OnPropertyChanged` forwards the exact arguments,
including null, and is harmless when no handler is subscribed. Handler
exceptions propagate. The class remains an abstract data contract and does not
provide a collection-view grouping engine.

The public oracle executed genuine managed reference code alongside the
candidate. Its evidence does not establish Windows rendering or native
integration. Historical preflight metadata failure and subsequent resolution
are preserved in the worker records; that failure is not final acceptance
evidence.

## Reproducing the recorded run

The source and caller freeze is checked before and after focused execution by
`run-focused.sh`. The accepted root invocation was:

```sh
bash validation/CollectionViewGroupParity/run-focused.sh \
  artifacts/pf-foundations-composed-v42/actor \
  /workspace/collection-view-group-v42-root-run \
  validation/CollectionViewGroupParity/records/root-v42
```

The genuine oracle reference was pinned to SHA-256
`2446f9a76b605f910a3c90fe4134f7b9c96b13f4b742b646363e7c5a43d69609`, MVID
`1448376b-42a6-4f5a-a823-636433cb698d`. The frozen genuine caller DLL was pinned
to SHA-256 `57a77ee86b56457304e5413355a1b5fa6a2d608c3607f45f5cf2f71d24def3d9`,
MVID `9c6b2699-6ece-44d6-9000-55d6a06ea08d`; its PDB SHA-256 is
`41d7296c1048e0d851060f82bd79888dda800119c23c1db72355b7feb4207fa6`.

The source and dependent project inputs were built into the composed v42 actor;
the exact command output and before/after manifests are retained compressed in
`records/product-build-v42/`. The captured raw coverage report's SHA-256 is
`67a23b7164c1ad539d723a342337709fc481d53ecc88aa101f713d96ed1ccb7d`.
The retained gzip coverage report has SHA-256
`12ea5ba35d5480e36fc02ba7ff5536e58ec939cfdc1be06fa66c06dc0af0745a`.
The compact gzip observation record has SHA-256
`b007af585b3219e66764bc6e413a4ffadf88bb0d0dedca905bf835a34a2b3f55`.

## Retained evidence

Paths below are relative to this directory.

- `records/root-v42/genuine-oracle.json`, `genuine-runtime-identity.json`,
  `observations.json`, and `observations.json.gz`: reference observations,
  runtime identity pins, candidate observations, and compact raw results.
- `records/root-v42/metadata.json` and `full-metadata-comparison.txt`: the
  actual product assembly metadata snapshot and full comparison result.
- `records/root-v42/coverage-gate.txt`, `coverage-receipt.json`, and
  `coverage.cobertura.xml.gz`: the gate, source-bound report, and compressed
  Cobertura report.
- `records/root-v42/focused-build.txt`, `focused-test.txt`, and `run.log.gz`:
  focused build and accepted test run.
- `records/root-v42/prelaunch-freeze-check.txt`, `source-freeze-check.txt`,
  `actual-manifest.json`, and `actual-restoration.json`: freeze checks and
  runtime actor/caller restoration evidence.
- `records/product-build-v42/pf-build.log.gz` and its adjacent compressed
  `*-before*`/`*-after*` files: product build, source, and dependency evidence.
- `records/worker/canonical-metadata.json` and
  `records/worker/genuine-public-oracle.json`: canonical 10.0.13 metadata and
  frozen public-oracle results.
- `records/worker/historical-preflight-initial.txt.gz`,
  `historical-failures.json`, and the historical fieldlike-event comparison
  records preserve the earlier preflight metadata failure and its resolution.

The validation source, genuine caller, focused tests, and launch script are
under this directory. Retained outputs document the completed run; rerunning
the commands is not required to reproduce the recorded binaries.
