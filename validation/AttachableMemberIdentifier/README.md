# AttachableMemberIdentifier validation

This slice validates the bounded CLR contract of `System.Xaml.AttachableMemberIdentifier` implemented in code commit `c5b58a3e`. See the [contract documentation](../../docs/attachable-member-identifier.md). It makes no claim about XAML parsing/loading or attached-property storage integration; the later property-services slice has separate documentation.

## Recorded results

- Canonical .NET 10.0.13 reference metadata matches the actual product public shape, including nullable-oblivious annotations. The normalized [reference](records/product/reference-shape.json) and [product](records/product/product-shape.json) shapes have an empty [comparison](records/product/metadata-comparison.diff).
- A genuine managed .NET 10.0.12 `System.Xaml` implementation supplies 217 public observations: 88 component/text/hash-formula cases, 121 equality pairs, four unrelated-object cases, and four derived-dispatch cases. The [raw oracle](records/product/oracle.json) and [raw product](records/product/product-probe.json) preserve hash values. Only process-dependent assembly identity/hash fields and raw component hashes are omitted from the [observation comparison](records/product/probe-comparison.diff); every formula check remains present and passes in [oracle](records/product/oracle-hash-formula.txt) and [product](records/product/product-probe-hash-formula.txt) receipts.
- The unchanged caller compiled against the canonical reference passes against the actual product: [run](records/product/canonical-caller-run.txt), [binary before](records/product/canonical-caller-before.sha256), and [binary after](records/product/canonical-caller-after.txt).
- The agent's actual-product run passes all three focused tests with zero failures/skips: [run](records/product/test-run.txt). Whole-file coverage is 12/12 executable lines and 12/12 branches (100% each): [receipt](records/product/product-coverage-receipt.json), [raw compressed Cobertura](records/product/coverage.cobertura.xml.gz).
- The independent root run also passes all three tests with zero failures/skips: [run](records/root/focused-tests.txt). Its independent whole-file receipt reports the same 12/12 lines and 12/12 branches: [receipt](records/root/coverage-receipt.json), [raw compressed Cobertura](records/root/coverage.cobertura.xml.gz). The assembly-wide 2.7% line summary in both actual-product logs is a different denominator from this whole-file gate.
- The strict product build completed in 6.57 seconds with zero warnings/errors: [build](records/product-builds/strict-build.txt). The [source manifest](records/product-builds/sources-before.sha256) passes its [after check](records/product-builds/sources-after-check.txt). Earlier isolated source tests and their [coverage receipt](records/source-coverage-receipt.json) are supplementary evidence, not the actual-product proof.

## Product identity and execution controls

The tested shared `System.Xaml.dll` includes concurrently authored property services. The identifier receipts do not attribute the entire assembly to the identifier change. The frozen [actor manifest](records/product/actor-before.sha256) records:

| Artifact | SHA-256 |
| --- | --- |
| DLL | `fc6d65c79e88f21c0cad0d6fa49c64486688c2191b92b65ab06ab304834db895` |
| PDB | `a96a200397152d7586e8ecb0e71cd69a8c0a461f4bcf8938796d55a572c6873d` |

The [actor after check](records/product/actor-after.txt) passes. Before launch, the independent root guard inspects actor metadata and checks that the execution copy has matching bytes: [prelaunch](records/root/prelaunch.json). During execution the fixture checks the expected assembly name, exact path, and independently extracted MVID `ec789588-1308-4803-b6a0-50fdbd8e017a`: [runtime identity](records/root/runtime-identity.json). Coverage can instrument runtime file bytes; the runtime hash is explicitly not asserted equal to the pristine actor hash. The root [execution-file manifest](records/root/execution-before.sha256) and [after checks](records/root/execution-after-check.txt) establish restoration across all retained execution files.

Independent review found no defect in the identifier implementation. Evidence is limited to the contracts and actor recorded here.

## Harness

`Metadata` compares public shape; `Probe` captures genuine/product observations; `Strict` provides isolated source compilation; `FocusedTests` exercises components, text, hash arithmetic, equality/derived dispatch, dictionary/set behavior, public shape and nullability; `Caller` tests unchanged canonical-reference consumer compatibility. `Prelaunch` derives independent execution expectations from the actor. `run-product.sh` accepts an evidence output directory and an optional `RPF_IDENTIFIER_PRODUCT_PATH` for an already-built product. Reproduction requires the repository's configured SDK/reference packs and genuine oracle assembly; no product build is performed by that script.
