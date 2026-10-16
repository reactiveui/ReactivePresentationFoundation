# GridLengthConverter validation

This validation covers the new public `System.Windows.GridLengthConverter`, its `GridLength` converter-attribute discovery, and its public constructor integration. The product behavior is documented in [grid-length-converter.md](../../docs/grid-length-converter.md). Changes to `GridLength` value semantics are separately owned and validated by [GridLengthValueParity](../GridLengthValueParity); this converter's coverage manifest selects the entire `src/RPF.PresentationFramework/GridLengthConverter.cs` file only.

## Oracle and public surface

[provenance.json](records/provenance.json) identifies the canonical 10.0.13 reference assembly and genuine managed actor, with managed runtime version 10.0.12 and ReadyToRun disabled. The oracle uses public metadata/XML and genuine public converter, constructor and `TypeDescriptor` calls. It does not read implementation bodies or private fields.

[PublicMatrix.cs](Shared/PublicMatrix.cs) captures 798 rows. [oracle.json](records/oracle.json), [source.json](records/source.json), [coverage-runtime.json](records/coverage-runtime.json) and [root-coverage-runtime.json](records/root-coverage-runtime.json) retain the reference, source-stage and final product observations. All 798 final product rows match, including normalized values, descriptor members/arguments/invocations, exception types, parameter names and messages. [source-diff.json](records/source-diff.json) is empty. [product-declaration-comparison.json](records/product-declaration-comparison.json) reports canonical public metadata equality; [reference-metadata.json](records/reference-metadata.json), [product-metadata.json](records/product-metadata.json), and [reference-xml.xml](records/reference-xml.xml) preserve the declaration evidence.

The matrix includes capability discovery versus direct conversion; null and invalid values/destinations; custom `IConvertible` culture forwarding; contexts that throw if accessed; `TypeDescriptor` discovery; Auto, pixel and star values; all four supported unit suffixes and unsupported suffixes; invariant, French, German and null cultures; current-culture fallback; signed zero, negatives, NaN, infinities, overflow and underflow; malformed tokens and whitespace; and complete constructor descriptors. Star formatting probes lie inside and exactly at the exclusive `2.2204460492503131e-15` distance from one, on both sides.

The [GenuineCaller](GenuineCaller) was compiled against canonical references, frozen, then run unchanged against the genuine and product actors. [reference-caller-oracle.json](records/reference-caller-oracle.json), [reference-caller-product.json](records/reference-caller-product.json), and [caller-freeze.sha256](records/caller-freeze.sha256) retain its identity and identical result:

```text
240|1,5*|Auto|Void .ctor(Double, System.Windows.GridUnitType)
```

## Final actor and checks

The final composed actor is `artifacts/presentation-converters-composed-v5/actor/PresentationFramework.dll`:

| Identity | Value |
| --- | --- |
| SHA-256 | `bdc57d0f575742ada19dd80a814b1dfa4a059f0b2240750e8598ce13e2952c55` |
| MVID | `c5f4d77c-1cc4-4f1f-962f-207c985eb545` |

The strict PresentationFramework build succeeded with zero warnings and zero errors in 42.66 seconds; see [the retained composed build log](records/product-build/build.log.gz). [product-build](records/product-build) also retains the actor hash and before/after source integrity records. `records/source-strict-build.log` retains an earlier failed source-stage build due to a magic-number analyzer diagnostic in the separately owned `GridLength.cs`; it is historical evidence, not the final build result.

[validation-summary.json](records/validation-summary.json) summarizes final metadata, behavior, caller and coverage results. The agent focused run passed 1/1 tests ([coverage-tests.log](records/coverage-tests.log)). The independent root rerun also passed 1/1, recorded by its successful test-process exit and complete runtime matrix. Both coverage receipts report:

| Scope | Covered | Total | Percent |
| --- | ---: | ---: | ---: |
| Whole converter executable lines | 37 | 37 | 100% |
| Whole converter branches | 38 | 38 | 100% |

The [agent receipt](records/coverage-receipt.json) and [root receipt](records/root-coverage-receipt.json) pass the 98% gate. Their Cobertura reports are [coverage.cobertura.xml](records/coverage.cobertura.xml) and [root-coverage.cobertura.xml](records/root-coverage.cobertura.xml). Assembly-wide coverage printed by the test runner includes unrelated code and is not the selected-file gate denominator.

[Evidence/Program.cs](Evidence/Program.cs) verifies copied actor DLL/PDB hashes and MVID before launch, records all pinned DLL/PDB/JSON inputs, and checks restoration after collection. The public matrix verifies the actual loaded assembly path and MVID against the independent prelaunch receipt. [coverage-before.json](records/coverage-before.json) / [coverage-after.json](records/coverage-after.json) and [root-coverage-before.json](records/root-coverage-before.json) / [root-coverage-after.json](records/root-coverage-after.json) retain both runs. Both report test exit code zero and `restored: true`, so temporary collector instrumentation did not persist in the pinned inputs.

## Retained rerun

From the repository root, with the retained composed actor, built validation tools and coverage gate available:

```bash
bash validation/GridLengthConverter/rerun.sh
```

The script copies the pinned actor into `artifacts/presentation-converters-composed-v5/gridlength-root-execution`, executes the focused public matrix with coverage under the evidence wrapper, writes `records/root-coverage*`, and runs the selected-file coverage gate. It does not rebuild the product or regenerate the genuine oracle. Source-stage build logs are retained for provenance; final product verification uses the composed assembly above.
