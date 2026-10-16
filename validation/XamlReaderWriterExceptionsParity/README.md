# XAML reader and writer exception parity

This fixture validates the public/protected API and bounded runtime behavior of [`XamlObjectReaderException`](../../src/RPF.System.Xaml/XamlObjectReaderException.cs) and [`XamlXmlWriterException`](../../src/RPF.System.Xaml/XamlXmlWriterException.cs). The [consumer guide](../../docs/xaml-reader-writer-exceptions.md) describes their contract. The evidence covers exception construction, XAML coordinate formatting, serialization data restoration, and protected-constructor calls through typed derived classes. It does not establish parser, object-graph, native, or full-platform parity.

## Retained evidence

- [Canonical metadata](records/reference-metadata-10.0.13.json) is compared to [product metadata](records/root-v41/product-metadata.json) from the frozen actor assembly using the WindowsDesktop reference pack **10.0.13**. The constructor-aware contract comparison passed. The canonical caller metadata and product metadata are produced by the fixture's `Metadata` project; [comparison log](records/root-v41/metadata-comparison.log) records `true`.
- [Genuine oracle observations](records/root-v41/genuine-oracle.json) come from the official managed `System.Xaml` **10.0.12** runtime assembly at `artifacts/reference-extension-oracle/System.Xaml.dll`, SHA-256 `dba0b135a53a2c7381bc36ad4d714ff4ecd88713127cdb2040b9d455ec921c48`, MVID `82506485-7970-479a-9c5a-1a8506ccd7a1`, pinned by [runtime identity](records/root-v41/genuine-runtime-identity.json). The frozen product actor's `System.Xaml.dll` has SHA-256 `dce1bc4fa2c3b5ef8035e18b3f90626308ec61c7af64314aa71b655706b1c055`, MVID `4200c27f-422c-4c34-904c-97975180a9db`. The unchanged canonical-reference-compiled caller is pinned by [actual manifest](records/root-v41/actual-manifest.json): SHA-256 `bb578582e59adf58929b0b2dacbd20e9614dbdf4510b4dd9de4a063ada4bf0dc`, MVID `bfd14a2f-10ab-4a90-874f-21cf1ed4d05e`. It compares **1,542 construction and coordinate cases**, **two serialization matrices**, and **12 serialization-edge rows**. It also checks all **8 canonical constructor rows**. Typed derived callers exercise each protected serialization constructor without `BinaryFormatter`.
- [Root run log](records/root-v41/run.log.gz), [coverage report](records/root-v41/coverage.cobertura.xml.gz), and [coverage receipt](records/root-v41/coverage-receipt.json) retain the independent root run and its whole-file coverage: **16/16 executable lines**, **0/0 branches (N/A)**. Both new source files were included in one unfiltered actual-DLL Cobertura report; the gate passed. [Restoration receipt](records/root-v41/actual-restoration.json), [prelaunch freeze check](records/root-v41/prelaunch-freeze-check.txt), and [postlaunch freeze check](records/root-v41/postlaunch-freeze-check.txt) retain the actor, caller, and runner integrity checks. The actor DLL/PDB set is under [frozen actor](../../artifacts/xaml-exceptions-composed-v41/actor), with its [SHA manifest](../../artifacts/xaml-exceptions-composed-v41/actor.sha256). The canonical caller's immutable DLL/PDB inputs are [compressed here](records/frozen-caller); source hashes are in [freeze.sha256](records/freeze.sha256).
- The root run used the Linux .NET 10.0.12 runtime (`Debian GNU/Linux 13`) and reference metadata from WindowsDesktop 10.0.13. A supplementary source-linked attempt was stopped before test execution when the root actor became available; its [stop record](records/source-linked-harness/STOPPED.txt) preserves why it is not acceptance evidence.

The oracle cases include default, message, message-plus-cause, null messages and causes, coordinate boundary values, culture-sensitive formatting, and inherited exception state. Serialization matrices cover round-trip entries, missing `Line`, `Offset`, or `Message`, null input/output, and absent `ClassName`. These observations are limited to the managed runtime and caller described above.

## Reproduction

The [canonical caller](Oracle/Program.cs), [oracle collector](Host/Program.cs), [focused contract test](FocusedTests/Contracts.cs), [launcher](Launcher/Program.cs), [metadata comparator](Metadata/Program.cs), and [runner](run-focused.sh) are retained with their original inputs. The root command was:

```sh
validation/XamlReaderWriterExceptionsParity/run-focused.sh \
  artifacts/xaml-exceptions-composed-v41/actor \
  artifacts/xaml-exceptions-composed-v41/root-v41-run \
  validation/XamlReaderWriterExceptionsParity/records/root-v41
```

The records preserve compressed root logs and coverage, oracle and runtime identity, source and caller freeze checks, metadata comparison, and collector restoration. This documentation update only read the retained source and records; it did not rerun builds, tests, or coverage.
