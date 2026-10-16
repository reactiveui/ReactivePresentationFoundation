# Size conversion parity evidence

This validation checks `Size` parsing and explicit formatting, `SizeConverter`, and `SizeValueSerializer` against genuine managed WPF WindowsBase behavior and .NET 10.0.13 reference metadata. It uses public typed calls; the genuine runtime identities are recorded in [root-final/genuine-runtime-identity.json](records/root-final/genuine-runtime-identity.json).

## Independent root result, 2026-10-16

[root-final/focused-test.txt](records/root-final/focused-test.txt) records 3/3 tests passing against the independently frozen `artifacts/geometry-converters-composed-v15/actor`. All 848 genuine rows match exactly, with no omitted oracle rows. [observations.json.gz](records/root-final/observations.json.gz) retains the actor results and [genuine-oracle.json](records/root-final/genuine-oracle.json) retains the official results.

The one unfiltered actual-DLL report is retained as [coverage.cobertura.xml.gz](records/root-final/coverage.cobertura.xml.gz), SHA-256 `9c4705043412a4e38fdb541f5a727c798afcea8f47eb0e21e8a3bf6b6849cd6e`. The [coverage receipt](records/root-final/coverage-receipt.json) applies [changed-lines.json](changed-lines.json) to the report: 21/21 executable lines and 18/18 branches, both 100%. Its scope is `Size.cs` line 133 and lines 139–162 (the complete changed explicit `IFormattable` and parsing spans), plus all of `SizeConverter.cs` and `Converters/SizeValueSerializer.cs`. The collector had no module/source/member filters and no reports were merged. This is scoped changed-code coverage, not whole-assembly or whole-`Size` coverage.

[conversions-metadata-comparison.txt](records/root-final/conversions-metadata-comparison.txt) passes the complete canonical converter/serializer declaration comparison, including constructor signatures, public/protected members, flags, NRT, parameter names and attribute constructor overloads. [full-metadata-comparison.txt](records/root-final/full-metadata-comparison.txt) deliberately retains a failure for the broader value-type audit: RPF's compatibility `Size.Deconstruct` extension remains. Do not report complete `Size` declaration parity.

The full analyzer/documentation source preflight passed with zero warnings and errors; its retained build log is [worker/preflight-build.txt](records/worker/preflight-build.txt). This source-linked preflight is supplementary to the actual actor execution. Root product builds are separate evidence.

## Identity and restoration

The [C# launcher](Launcher/Program.cs) independently compares original actor/canonical caller DLL/PDB bytes with runner copies before collection and writes an immutable manifest. Tests assert loaded assembly paths and MVIDs against these prebound values. The collector may instrument runner bytes temporarily; the acceptance rule checks exact restoration afterward rather than demanding pristine runner SHA values during collection. [actual-manifest.json](records/root-final/actual-manifest.json) and [actual-restoration.json](records/root-final/actual-restoration.json) retain the full original/copy/caller pins and restoration hashes.

Frozen `RPF.WindowsBase.dll`: SHA-256 `4290b8233b2a6c660e2432c55b246fdb20253b3efd5f6a2a06186f465fc56984`, MVID `cf41a246-de55-4ddc-8a78-3826862230fa`.

Canonical caller `SizeConversionParity.Genuine.dll`: SHA-256 `b5f1ae50e0f3940c022b341b4925df033acf16fb6cb10939d597e3dd9dab19e6`, MVID `7ffcb249-1996-408d-b32f-ea807e217500`. A run builds this caller once and executes that exact caller against both genuine and actor assemblies. Git revision information is disabled for stable caller identity across unrelated repository commits.

The frozen product source SHA-256 values, also retained in [worker/freeze.sha256](records/worker/freeze.sha256), are:

| Source | SHA-256 |
| --- | --- |
| `src/RPF.WindowsBase/Size.cs` | `747c862d01174f3d4fbfff89098d85f5c55519820aa592bfc870350e44094faa` |
| `src/RPF.WindowsBase/SizeConverter.cs` | `2e3cee4f66182d918fbe1faaa73537f6105801afc79eecfbd770e1d9b440b4b4` |
| `src/RPF.WindowsBase/Converters/SizeValueSerializer.cs` | `0694defbab7afd2a69d08e448b00fcf462fa4f7a8d7befbf86670d808aa1ca79` |

## Replay

From `/workspace/ReactivePresentationFoundation`, with the frozen actor and genuine assemblies available, use fresh output directories. Do not reuse a runner currently being collected or overwrite retained final records:

```bash
bash validation/SizeConversionParity/run-focused.sh \
  artifacts/geometry-converters-composed-v15/actor \
  artifacts/size-conversion-replay-fresh \
  artifacts/size-conversion-replay-fresh-records
```

The script activates `/workspace/setup/activate.sh`, sets `DOTNET_PROCESSOR_COUNT=2` and `COMPlus_ReadyToRun=0`, builds validation helpers serially, revalidates the complete genuine oracle, then executes the same canonical caller against the actor under coverage. It performs metadata comparisons, the changed-code coverage gate and the frozen source check. It expects the shared `validation/ChangedCodeCoverage/bin/Release/net11.0/ChangedCodeCoverage.dll` gate to exist. The full metadata comparison's retained difference is expected; converter/serializer comparison must pass.

## Historical failures and limits

`records/worker/` contains development baseline failures; `records/worker-final/` contains worker acceptance and is distinct from root review. [historical-root-prelaunch-metadata-build/diagnostic.txt](records/historical-root-prelaunch-metadata-build/diagnostic.txt) preserves the earlier root helper build failure before any test/collector launch and the caller Git informational-version drift diagnosis. These historical failures do not replace or augment the fresh root-final collection.

The focused corpus covers parsing error precedence (including negative dimensions before trailing tokens and `Empty` token errors), formatting cultures, converter/serializer public behavior and metadata. It does not prove every possible input, native Windows behavior, Windows rendering, all target frameworks or full WPF parity. Shared tokenization is supplied by `Vector.ReadToken`/`Vector.RequireEnd`; this report's denominators cover the declared Size conversion spans and files only.
