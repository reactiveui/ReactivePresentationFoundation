# XamlXmlReader parity evidence

This validation records the behavior of the new `System.Xaml.XamlXmlReader` implementation against the genuine managed `System.Xaml` runtime. The accepted actual-product run is `records/actual-v125`; it executed one unfiltered process against the composed product actor and passed all **167** cases: the original canonical suite of 113 cases plus 54 unique supplemental cases. The supplemental suite replaces overlapping earlier cases rather than counting the old 40/50-case sets again.

The cases cover all 16 public constructors across `Stream`, `TextReader`, file-name, and `XmlReader` inputs; schema and settings overloads; null and malformed inputs; complete node sequences; namespaces and schema identity; markup-extension parsing; compatibility processing; settings snapshots; line information; EOF, close and disposal; input ownership; and parser error phase and public exception observations. Historical foundational regressions for the existing `System.Xaml` node, settings, and pipeline behavior remain separately recorded as data-only evidence.

The actual-product coverage receipt is also a single unfiltered run. Whole-file coverage for the four new executable files passed the 98% threshold: `XamlXmlReader.cs` 80/80 lines and 30/30 branches; `XamlXmlParser.cs` 393/395 lines and 365/370 branches; `XamlXmlParser.Markup.cs` 129/130 lines and 104/104 branches; and `XamlUnexpectedParseException.cs` 2/2 lines. The new internal four-argument `XamlParseException` constructor covered 2/2 executable lines and has no branches. Across the complete selected source set, coverage was **606/609 lines** and **499/504 branches**.

The producer run used actor artifacts from `artifacts/xaml-readers-composed-v124`. Actor and source-module receipts reported 32.61 seconds and 19.50 seconds respectively, each with zero warnings and errors. The full manifests retain SHA-256 and MVID identities, source and runtime paths/MVIDs, and complete inventory-restoration checks. The actual run's prelaunch and postlaunch checks preserve source and dependency/build-input inventories. The canonical public metadata comparison used the WindowsDesktop 10.0.13 reference metadata; execution used the genuine managed System.Xaml 10.0.12 runtime. These are separate roles and versions.

## Scope and comparison limits

All stable public observations matched in the accepted 167-case run. The comparison excludes only the raw diagnostic field of the exact eight-key error record; raw diagnostics and their differences remain preserved for review. Stack traces and `TargetSite` are environment- and build-dependent and were not asserted equivalent. The evidence does not establish full XAML language support, object construction or markup-extension evaluation, native Windows behavior, or full WPF parity. The object reader has its own separate validation record.

## Retained evidence

The principal accepted run files are in `records/actual-v125/`:

- `actual-observations.json` contains the original 113 candidate observations. `actual-observations.json.supplemental-v119.json` contains the 54 unique replacement/supplement observations, and `actual-observations.json.suites.json` records the unfiltered 167-case pass.
- `actual-observations.json.audit.json`, `actual-manifest.json`, and `actual-restoration.json` retain audit results, identities and byte hashes, and restoration/inventory evidence.
- `coverage-gates/complete-coverage-receipt.json` records the whole selected-file result. Per-file gates and `coverage.cobertura.xml.gz` preserve file details and the coverage report.
- `focused-build.log`, `focused-test.log`, and `test-exit-code.txt` retain execution logs and exit status. `source-prelaunch-check.txt` and `source-postlaunch-check.txt` preserve source-state checks.

The `ActualV87/` subtree preserves the frozen canonical caller and replay tooling, including original 113-case fixtures and supplement tooling. `records/product-build-v124/` retains producer build receipts, and `records/metadata-root-v124/` retains the 37-row canonical reader metadata inventory and comparison material. The canonical metadata is reference metadata only; the runtime oracle is the separately identified genuine 10.0.12 managed assembly.
