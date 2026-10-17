# DataObjectCopyingEventArgs parity V1546

GenuineCaller compiles against genuine WindowsDesktop 10.0.13 ref/net10.0 assemblies via OfficialReferenceDirectory. It runs against the six physical candidate assemblies in CandidateDir, checked by ClosureGuard. No producer assemblies are copied by this fixture.

Metadata uses the shared FullMetadata observer without filtering; compare the complete public/protected contracts of System.Windows.DataObjectCopyingEventArgs and System.Windows.DataObjectCopyingEventHandler in PresentationCore against genuine 10.0.13 references.

FocusedTests uses TUnit and Microsoft.Testing.Extensions.CodeCoverage. Its behavioral entry points cover both constructor flags, null validation with the dataObject parameter name, real and opaque custom IDataObject payloads without enumeration or member calls, inherited routed state, and the real DataObject.CopyingEvent owner registration. They also cover sticky CancelCommand state independent of Handled, typed multicast order and shared state, null sender/delegate, unrelated delegate types, and exception identity with later handlers skipped after failure.

The default changed-lines.json selects the whole new executable production file (ranges:null), with a minimum of 98% line and branch coverage. DataObjectCopyingEventHandler.cs is a declaration-only delegate; executable coverage is N/A and it is excluded from the executable denominator. The accepted whole-source measurement is 8/8 executable lines (100%) and 0/0 branches (branch coverage N/A), satisfying the applicable line threshold. This is selected-source coverage, not assembly-wide coverage.

Guidance retains the full canonical v10.0.0 source including the handler, MIT license, canonical URLs and SHA-256 hashes. The accepted frozen V1560 fifth strict build completed with 0 warnings and 0 errors in 85.96 seconds; its closure contains six modules and 1,103 PDB sources. The official WindowsDesktop 10.0.13 reference caller compiled and executed against the candidate closure. The focused launcher ran on actual .NET 10.0.13 with 3 passed, 0 failed, and 0 skipped tests.

Complete declared public/protected metadata passed both raw and semantic equality against the official references, including nullable encodings. Mutation checks rejected 113 leaf mutations for DataObjectCopyingEventArgs and 159 for DataObjectCopyingEventHandler.

Accepted evidence is retained under `/tmp/recovery-v1560-results/`: `DataObjectCopyingEventArgs-comparison.json`, `DataObjectCopyingEventHandler-comparison.json`, `DataObjectCopyingEventArgsParityV1546-focused-launcher/` (receipt and output), `DataObjectCopyingEventArgsParityV1546-coverage.cobertura.xml`, and `DataObjectCopyingEventArgsParityV1546-whole-source-coverage.json`. The durable root archive and seal are accepted.

This fixture exercises construction and the protected typed dispatch hook. It does not establish an automatic Clipboard pipeline, editor copy commands, Clipboard writes, drag initiation, or drag-and-drop integration, and it is not a Windows WPF runtime replay.

Durable accepted evidence: [sealed archive](../../docs/validation/dataobject-events-2026-10-17/evidence.tar.gz), [SHA-256 manifest](../../docs/validation/dataobject-events-2026-10-17/SHA256SUMS), and [root dossier](../../docs/validation/dataobject-events-2026-10-17/README.md). Receipts listed above are retained inside the archive under `results/initial/`; `/tmp` paths identify their original execution locations. The independent seal verified the outer archive checksum, every inner checksum, actor/runner/tool binary pins, and all nine selected production-source comparisons.
