# Managed contracts — 18 October 2026

Five sections have actual main build, focused-test and metadata evidence: three PresentationCore inertia wrappers plus `AngleUtil`; `ValueSource` plus the internal WindowsBase enum; `XmlAttributeProperties`; `IHierarchicalVirtualizationAndScrollInfo`; and the `ValidationError` alignment. This record updates the earlier source-preparation dossiers without erasing their provenance.

| Evidence | Actual result | Retained record |
| --- | --- | --- |
| Strict full test-project build, original coverage actor | PASS, 0 warnings/errors, 149.046 s | [v3151](evidence/new-contracts-main-build-v3151/receipt.json) |
| Strict full build after external changes were reconciled | PASS, 0 warnings/errors, 170.485 s | [v3170](evidence/new-contracts-reconciled-build-v3170/receipt.json) |
| Focused coverage-run tests | PASS 63: inertia 29, ValueSource 8, XML 11, interface 9, ValidationError 6 | [v3159](evidence/new-contracts-tests-v3159/) |
| Reconciled-actor tests | Same 63 PASS; 8 BindingExpression regression cases PASS | [v3180](evidence/new-contracts-reconciled-tests-v3180/) |
| Whole-file executable coverage gates | All seven PASS: 210/210 lines, 76/76 branches | [v3163](evidence/new-contracts-coverage-gates-v3163/) |
| Exact raw public/protected metadata, genuine runtime | All seven public types PASS | [v3178](evidence/new-contracts-full-metadata-v3178/) |
| Exact raw public/protected metadata, genuine reference | Six PASS; XmlAttributeProperties FAIL | [preserved reference failure](evidence/new-contracts-full-metadata-v3178/XmlAttributeProperties/compare-genuine-reference/stdout.log) |
| Genuine oracle execution | Three PresentationCore cases FAIL at DirectWriteForwarder initialization; ValueSource PASS; native attempts 0 | [v3156](evidence/next-oracle-genuine-run-v3156/) |

`XmlAttributeProperties` has an explicit static constructor, matching genuine runtime metadata and source. The reference-only `BeforeFieldInit` flag differs. The raw comparison failure is retained, with no normalization and no claim of full reference parity. The comparison tool checks all declared public/protected metadata and retains mutation results in each comparison output. `AngleUtil` and the internal enum are not public-type metadata comparisons.

[Per-section test and coverage counts](coverage/section-counts.md) distinguish each section from the cohort totals.

## Source, test and actor boundaries

[source](source/) contains exact preparation-time copies of all nine product files, including the seven measured files and the two declaration-only files. [tests](tests/) retains the five focused fixture sources and the additional BindingExpression regression fixture. [current-source-tests-sha256.txt](current-source-tests-sha256.txt) pins these bytes. The seven gate results record the corresponding source hashes and whole-file selection. Enum/interface executable coverage denominators are zero, therefore N/A; test fixture code does not enter product coverage. Root must review source-hash agreement before promotion.

Coverage belongs to the v3151 actor. [The six pre-instrumentation hashes](evidence/new-contracts-tests-v3159/pre-instrumentation.sha256) identify its three DLL/PDB pairs. The [first terminal receipt](evidence/new-contracts-tests-v3159/initial-three-groups-terminal-receipt.json) records 18 successful hash checks after the first three groups, followed by a disk-full directory creation failure: that loop's overall exit is 1. The [remaining receipt](evidence/new-contracts-tests-v3159/remaining-two-groups-terminal-receipt.json) records 12 successful checks and exit 0. All five individual test receipts passed; the initial loop is not described as passing. The surviving old-actor backup files have a separate [preparation-time inventory](coverage/old-actor-backup-sha256.txt).

The later v3170 actor was rebuilt after unrelated external changes. [current-actor-sha256.txt](current-actor-sha256.txt) pins its test DLL/PDB and three product DLL/PDB pairs as observed during packet preparation; it is a hash inventory, not a PDB/source binding seal. The metadata helper's [reconciled manifest](metadata-helper/manifests/actual-main-reconciled-v3178.tsv) separately records the metadata actor. Coverage is not represented as rerun on the rebuilt actor.

All five [raw coverage reports](coverage/) are retained as ordinary deterministic gzip streams. [Raw hashes](coverage/raw-report-sha256.txt) preserve the relocated reports' identities. The first three reports were moved to `/tmp/new-contracts-coverage-v3159` with the same hashes after workspace exhaustion; the original receipt paths remain intact. The gate results pin report hashes as well as source hashes. Decompressed hash output is retained for review; root owns independent verification. No older binary archive is copied here.

## Reproduction and provenance

[metadata-helper](metadata-helper/) retains the full v3164 C# helper sources, project, extraction shell source, input manifests, package licenses and provenance. [The helper build](evidence/direct-main-metadata-build-v3171/) and all raw extraction/comparison logs and bounded-process receipts are retained. Reference/runtime inputs are genuine WPF 10.0.13; raw extraction output records SHA-256, MVID and assembly/type metadata. The helper's original and reconciled manifests remain separate. Build/test receipts preserve exact commands, executable hashes, working directories, time limits and results, including the earlier v3145 attempt and restore history. The build's source-proof target is retained without claiming a PDB seal.

The complete unmodified upstream sources and full MIT licenses remain in the five section dossiers linked below. The pinned source authority is dotnet/wpf `4726a1a94599e1c2aa090f5326e2ca930f016c7d`. The older preparation dossiers are retained as `PREPARATION.md`, including inherited archive identities; this packet does not claim that the full upstream archive was resealed.

- [Inertia wrappers and AngleUtil](../presentationcore-inertia-behaviors-2026-10-18/README.md)
- [ValueSource and internal enum](../value-source-2026-10-18/README.md)
- [XML attributes](../xml-attribute-properties/README.md)
- [Hierarchical interface](../hierarchical-virtualization-interface-2026-10-18/README.md)
- [ValidationError alignment](../validation-error-2026-10-18/README.md)

These results establish the listed managed contracts and portable tests. They establish no genuine Windows inertia behavior, native input integration, public property-source query, complete virtualization algorithm or end-to-end XAML compatibility. The genuine oracle failure remains visible. No managed program, build, test, Git action, archive seal or PDB verification was performed by the packet preparer.
