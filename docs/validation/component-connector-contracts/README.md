# Connector boundary validation

The product delta is two annotation directives around the existing `Connect` declaration. `summary.json` states the contract, exact scope and historical setup qualifications. `records/body-audit.json` checks all existing own System.Xaml types/members and executable bodies against the frozen published before assembly; reference access is limited to the public interface metadata. The selected final raw interface contract is exact without attribute filtering.

The original physical caller and projects remain under `/dev/shm/rpf-component-connector-contracts/Fixtures`; `records/caller-before.sha256` pins them. Genuine compilation succeeds; the same source through the original RPF SDK project fails before with one `CS8604`, then succeeds after with zero warnings/errors. The published project copy has a repository-relative default root for reuse; the caller bytes are identical. Its separately compiled binary may differ because source/PDB paths differ.

`records/final-full-xml.json` parses every result and counter from the single final current-parent replay: 412 WindowsBase, 1,722 presentation and 169 Skia cases, all Passed with actual numeric exit zero. Retained actors are appropriate for this annotation-only slice and remain guarded byte-for-byte. Raw reports remain ignored at the paths in `records/ignored-raw-results.sha256`; they are not duplicated here.

The original genuine caller binary and the SDK binary return 31 under the real compatibility host, observing the exact private System.Xaml candidate. The plain caller does not load PF/WB, and those unused families are not forced into its ownership check. `Baml-final.json` separately proves actual BAML loader consumption with pinned private SX/PF/PC/WB/Core/BAML actors. The BAML producer's eight source files match current repository source; its historical strict-build binary is reused, with no loader or fixture edit.

The normal SX build belongs to the published `6c6a4fce` source epoch and uses the normal repository props, generator, templates, analyzers and reference assembly generation. The final composition pulls published `2b397875` and combines its other 15 products with the unchanged candidate SX trio. `records/SX-current-source-continuity.diff` is empty for the selected SX producer code/configuration. The old package-only README is retained in the frozen producer mirror; it is not the current user documentation.

Recompute the own-body/canonical contract check with the supplied C# BodyAudit tool:

```sh
dotnet build validation/ComponentConnectorContracts/BodyAudit/BodyAudit.csproj -c Release \
  -p:CecilLibraryPath=/absolute/path/to/Mono.Cecil.dll -warnaserror
dotnet validation/ComponentConnectorContracts/BodyAudit/bin/Release/net10.0/BodyAudit.dll \
  /absolute/before/System.Xaml.dll /absolute/after/System.Xaml.dll \
  /absolute/WindowsDesktop/reference/System.Xaml.dll
```

The rich metadata reader accepts WindowsDesktop-reference directory, core-reference directory, compatible MetadataLoadContext DLL, new output JSON path and optional candidate SX DLL. Its project currently pins the audited SDK10 MetadataLoadContext installation; adjust that reference path for another installation. The BAML observer accepts genuine fixture DLL, compiled BAML path and new output JSON; it needs a staged compatibility-host runtime and `CompatibilityLibraryPath` when built. Neither tool supplies a framework XAML producer.

The `historical-setup-and-caches.sha256` ledger preserves the original cache-containing before ledger, its expected three obj-cache differences, wrong-directory guard failure, and initial missing-shim host failure. Those are historical receipts, not current passing guards. The corrected source/receipt guard, correct-directory guard and host002 receipts are authoritative. Caller assertions and warning policy were not weakened.

These are Linux managed-runtime checks on .NET10.0.12. No native Windows/macOS or complete-WPF certification is claimed. There is no performance algorithm to benchmark: the audited executable bodies and storage remain unchanged.
