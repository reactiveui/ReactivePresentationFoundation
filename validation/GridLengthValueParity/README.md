# GridLengthValueParity

This fixture checks `System.Windows.GridLength` and `System.Windows.GridUnitType` against the canonical .NET 10 Windows Desktop declaration and genuine public behavior. The [value-contract guide](../../docs/grid-length.md) describes the supported behavior. Converter parsing and integration belong to the separate [GridLengthConverter fixture](../GridLengthConverter/README.md).

`Metadata` reads public PE metadata without loading the target assembly or reading method bodies. `Compare` requires exact normalized agreement for type flags, base types, interfaces, attributes, public fields, enum literals, properties, methods, parameter names, and signatures. `GridUnitType` has `Int32` storage and the literals Auto/Pixel/Star = 0/1/2. `GridLength` implements `IEquatable<GridLength>`, has the canonical converter attribute, and retains the canonical unspecified reference nullability and absence of readonly attributes.

`Probe` runs `Shared/PublicMatrix.cs` through public reflection. `GenuineCaller` compiles directly against Microsoft.WindowsDesktop.App.Ref 10.0.13, without a product project reference; `CallerHost` executes that unchanged caller against the oracle and the composed candidate. Both paths compare 2,688 cases exactly. The matrix covers finite signed values, negative zero bits, default/Auto normalization, invalid units, NaN and infinities with validation precedence, equality/operators, hashes, object mismatches, invariant formatting under four cultures, and 33 Star weights around one. The genuine oracle is the retained oracle actor identified by path, SHA-256, and MVID in `oracle.json`; its execution evidence is distinct from the canonical reference metadata comparison.

The focused contracts assert that default and Auto expose value 1 and hash 0; finite negatives are accepted by the value constructors; Pixel and Star preserve negative zero; NaN precedes infinity and unit checks; and each constructor failure has the canonical `ArgumentException` type, message, and null parameter name. Near-one Star formatting uses the strict distance threshold `2.2204460492503131e-15` while equality remains exact.

| Retained record | Evidence |
| --- | --- |
| [canonical-metadata.json](records/canonical-metadata.json) | Canonical public declarations. |
| [metadata-source-comparison.json](records/metadata-source-comparison.json), [source-metadata-equality.json](records/source-metadata-equality.json) | Linked-source metadata agrees for both types. |
| [actual-metadata-comparison.json](records/actual-metadata-comparison.json), [actual-metadata-equality.json](records/actual-metadata-equality.json) | Composed product metadata agrees for both types. |
| [oracle.json](records/oracle.json), [source-oracle.json](records/source-oracle.json), [source-behavior-equality.json](records/source-behavior-equality.json) | Public reflection oracle and matching linked-source results, 2,688 rows. |
| [actual-oracle.json](records/actual-oracle.json), [actual-behavior-equality.json](records/actual-behavior-equality.json) | Matching composed product results, 2,688 rows. |
| [genuine-caller-oracle.json](records/genuine-caller-oracle.json), [actual-genuine-caller.json](records/actual-genuine-caller.json), [actual-genuine-caller-equality.json](records/actual-genuine-caller-equality.json) | Unchanged canonical-reference-compiled caller produces matching oracle/product rows. |
| [actual-binary-provenance.sha256](records/actual-binary-provenance.sha256) | Retained binary provenance. |
| [focused test report](records/actual-focused/FocusedTests-linux-net10.0.tunit-report.json) | Six of six focused product tests pass. |
| [root coverage receipt](records/root/coverage-receipt.json), [root coverage](records/root/coverage.cobertura.xml.gz), [root execution log](records/root/run.log.gz) | Independent root execution passes 6/6 focused tests and covers all 27 lines and 24 branches in `GridLength.cs`. |
| [root inputs](records/root/inputs-before.sha256), [root input verification](records/root/inputs-after-check.txt) | Exact execution inputs remain unchanged across independent verification. |
| [shared strict product build](records/product-build/build.log.gz), [source hashes](records/product-build/sources-before.sha256), [source verification](records/product-build/sources-after-check.txt), [actor hashes](records/product-build/actor.sha256) | PresentationFramework builds in 42.66 seconds with zero warnings and errors; inputs remain unchanged. |

Product execution targets the shared composed actor at `artifacts/presentation-converters-composed-v5/actor/PresentationFramework.dll`. Whole-file `GridLength.cs` coverage is 27/27 executable lines and 24/24 branches (100%); it measures the actual product implementation, not the linked-source stand-in. The independent root run is retained under `records/root`.

This validation does not claim full-suite or hourly regression execution. `RowDefinition.Height` and `ColumnDefinition.Width` currently lack the relevant dependency-property validation callbacks; their assignment validation is a separate follow-up, and negative finite constructor acceptance must not be presented as proof of Grid assignment-validation parity.
