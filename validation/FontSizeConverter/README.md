# FontSizeConverter validation

This fixture validates the public `System.Windows.FontSizeConverter` declaration and behavior. [The contract notes](../../docs/font-size-converter.md) describe units, culture, special values, exception ordering and the framework's capability/conversion inconsistencies.

## Evidence and provenance

`Shared/PublicMatrix.cs` uses public `TypeConverter` calls to collect 2,714 ordered observations: capability checks, boxed input types, strings and absolute units, special values, four culture settings, all selected output destinations, a context that throws on access, and explicit current-culture fallback. Results include runtime types and invariant round-trip numeric values; failures retain exception type, parameter and message. `FocusedTests/Tests.cs` compares every complete row to the frozen genuine result, with a row-count check.

The genuine behavior oracle is the managed Windows Desktop 10.0.12 `PresentationFramework.dll`, probed through public calls only. No genuine method bodies or private implementation were inspected to guide this converter. The canonical declaration and caller reference is Windows Desktop 10.0.13 at `/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0/PresentationFramework.dll`. `Metadata/Program.cs` reads declaration metadata without loading the target or reading method bodies. Declaration comparisons include base type, type/method flags, signatures, parameter names and custom attributes, including nullable metadata. Assembly identity and raw signature tokens are normalized for cross-assembly comparison.

| Record under `records/` | Purpose and result |
| --- | --- |
| `oracle.json`, `oracle-metadata.json` | Genuine public behavior and declaration observations |
| `reference-metadata.json`, `oracle-declaration-comparison.json` | Canonical reference declaration; genuine declaration matches |
| `source.json`, `source-comparison.json`, `source-metadata.json`, `source-declaration-comparison.json` | Source-linked probe and declaration checks; 2,714 rows match and declaration matches |
| `actual.json`, `actual-comparison.json`, `actual-metadata.json`, `actual-declaration-comparison.json` | Actual composed `PresentationFramework` actor; 2,714 rows match and declaration matches |
| `actual-coverage.cobertura.xml`, `actual-coverage-receipt.json` | Actual-actor whole-converter coverage: 38/38 executable lines and 40/40 branches, both 100%; 98% threshold passes |
| `reference-caller-oracle.json`, `reference-caller-actual.json` | Same canonical-reference-compiled caller runs against both actors with identical result |
| `freeze.sha256`, `actual-before.sha256`, `actual-after.sha256` | Frozen source/caller and actual-run input identity checks |
| `root/` | Retained independent root run, metadata, caller, coverage and input checks |
| `product-build/` | Compressed strict build logs, source/dependency input checks and actor hashes |

The actual actor is the composed build at `artifacts/font-converters-composed-v6/actor/PresentationFramework.dll`, SHA-256 `faf347a65a1d712f7915adf2b8a809c6119d400b4e562fcceb72a26430aa8e19`, MVID `efb96508-0151-4e3a-af47-42bbee27110f`. The genuine oracle SHA-256 is `2446f9a76b605f910a3c90fe4134f7b9c96b13f4b742b646363e7c5a43d69609`, MVID `1448376b-42a6-4f5a-a823-636433cb698d`.

`GenuineCaller/Calls.cs` is compiled against the canonical reference, then loaded unchanged by `CallerHost` alongside each selected actor. Both runs record caller SHA-256 `00b8ddcc9b19fdeafefcd87efaf5e0e255b32bc854d96f960be46635defe9890` and result `True|True|False|True|False|16.666666666666664|12,5|12`. This checks constructor/override binding and representative culture and numeric output behavior without recompiling for RPF.

## Actual assembly checks

The strict composed PresentationFramework build reports zero warnings and zero errors in 48.45 seconds; its retained log is `records/product-build/pf-build.log.gz` (originally `artifacts/font-converters-composed-v6/pf-build.log`). Agent and independent root focused runs each pass 1/1 tests against the actual actor with the frozen genuine matrix. The independent root run is retained in `records/root/` from `artifacts/root-font-size-review-v6`: `observations.json.gz`, `run.log.gz`, `coverage.cobertura.xml.gz`, `coverage-receipt.json`, `metadata-comparison.json`, `canonical-caller.json`, `inputs-before.sha256` and `inputs-after-check.txt`. It independently records the same declaration, caller result, and 38/38-line, 40/40-branch coverage. Its input checks cover both the execution copy and composed assembly/dependency inputs, plus the unchanged caller.

Coverage percentages refer to this converter's executable source lines and branches, not the whole PresentationFramework assembly. The source-linked probe is supplementary; actual-assembly execution and coverage establish the product result. Evidence covers managed converter behavior on this runtime and does not claim native UI/text rendering, font-size property validation, or behavior on every runtime. In particular, numeric cast edge results are recorded runtime observations.
