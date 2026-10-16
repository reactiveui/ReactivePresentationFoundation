# FontStretch value parity validation

Retained status: **declarations match; source-guided tests pass; genuine runtime execution blocked**. Scope is `FontStretch` and `FontStretches`, including the converter discovery attribute. See the [behavior guide](../../docs/font-stretch.md).

## Evidence boundaries

| Evidence | Version and scope | Records |
| --- | --- | --- |
| Canonical declarations | Microsoft.WindowsDesktop.App.Ref 10.0.13; public declarations, explicit interface implementation, attributes including constructor signatures, parameter names, flags, interfaces, and NRT | `reference-metadata.json`, `actor-metadata.json`, `actor-reference-declaration.json`, `actor-actor-declaration.json`, `actor-declaration.txt` |
| Source guidance | Public MIT WPF v10.0.0 FontStretch and FontStretches C# | `source-provenance.json`, `upstream-FontStretch-v10.0.0.cs.txt`, `upstream-FontStretches-v10.0.0.cs.txt`, `upstream-LICENSE-v10.0.0.txt`, `upstream-source.sha256` |
| Unchanged canonical caller | Caller compiled against the canonical reference before product replay | `genuine-build.txt`, `frozen-caller.sha256`, `caller-hash-check.txt` |
| Product execution | Frozen root-built v8 actor, plain and coverage modes | `actor-plain.txt`, `actor-coverage.txt`, `actor-plain-before.json`, `actor-plain-after.json`, `actor-coverage-before.json`, `actor-coverage-after.json` |
| Coverage | Entire FontStretch.cs and FontStretches.cs files | `coverage-manifest.json`, `actor-coverage.cobertura.xml`, `actor-coverage-receipt.json` |
| Consumer review | Managed storage/collections, Skia width conversions, Rust and P/Invoke boundaries | `consumer-review.json`, `consumer-search.txt` |

Record names are relative to [records](records/). [Source provenance](records/source-provenance.json) retains upstream URLs; [source hashes](records/upstream-source.sha256) pin retained MIT source and license. This is **SOURCE GUIDANCE**, not observed Microsoft runtime behavior. Genuine PresentationCore **10.0.12** remains blocked by Windows native dependencies; the [historical converter runtime attempt](../FontStretchConverter/records/oracle-runtime-10.0.12.json) produced zero behavior observations. Declaration metadata inspection does not inspect Microsoft binary method bodies.

## Declaration correction and layout

The canonical converter discovery attribute is `TypeConverterAttribute(Type)`, represented in C# as `[TypeConverter(typeof(FontStretchConverter))]`. The historical converter checker compared only the serialized attribute payload; for this type name the string and Type constructors produced identical payload bytes. That historical check therefore did not establish constructor parity. Current metadata includes constructor parameter signatures and matches the Type overload. Raw historical converter records remain unchanged.

The comparison also covers nullable oblivious metadata, a plain non-readonly struct implementing only `IFormattable`, the explicit formatting method, and all ten named properties. Canonical reference `ClassLayout.Size=1` is retained in raw metadata as a reference-stub artifact and excluded from normalized comparison. Layout flags and packing remain in scope. The unchanged reference caller verifies production `Unsafe.SizeOf` and `Marshal.SizeOf` are both **4**, with offset-Int32 storage (`width - 5`) for every width.

## Frozen product and results

Selected actor: `artifacts/font-values-composed-v8/actor/PresentationCore.dll`.

- SHA-256: `ddda71e9b13c062d059cc75fd4b26dc57419e9200c275d25d681f79b18fa0296`
- MVID: `a5e3ee8e-8da2-44ce-8fcb-695b6898c43a`
- Strict root build: [PresentationCore](records/product-build/pc-build.log.gz), **40.28 seconds**, and [PresentationFramework](records/product-build/pf-build.log.gz), **72.10 seconds**, each **0 warnings and 0 errors**. [Product-build records](records/product-build/) also retain source and dependency freeze checks and actor hashes.

[Actor results](records/result.json) record **7/7 tests passed** in plain mode and **7/7 passed** with coverage, with zero failures or skips. The [coverage receipt](records/actor-coverage-receipt.json) passes the 98% gate: **29/29 executable lines and 2/2 branches, both 100%**. Non-executable declarations and comments do not enter the denominator. Tests exercise nine widths, ten named properties, default/Medium aliases, all 81 comparison pairs and six operators, exact comparison differences, equality, hashes and collections, formatting and ignored providers, range failures, discovery, NRT, and four-byte storage. These counts establish source-guided product execution, not genuine oracle equivalence.

Prelaunch and after-run receipts pin actor paths, hashes, and MVID and verify restoration after coverage. Frozen source, validation, and caller hashes are retained in `frozen-source.sha256`, `frozen-validation.sha256`, and `frozen-caller.sha256`. The consumer review found no required changes outside this family: Skia receives the same integer widths; equal-width values retain equal hashes; no FontStretch storage or signature was found at native boundaries.

The independent root rerun also passed **7/7 plain tests and 7/7 coverage tests**, with **29/29 lines and 2/2 branches, both 100%**. [Root records](records/root/) retain `run.log.gz`, `coverage.cobertura.xml.gz`, prelaunch and after-run coverage receipts, and the [root coverage receipt](records/root/actor-coverage-receipt.json).

## Rerun

From the repository root, with the frozen actor, built Evidence and Metadata tools, frozen canonical caller, coverage gate, and `/workspace/toolchains/dotnet/dotnet` available:

```bash
bash validation/FontStretchValueParity/rerun.sh artifacts/font-values-composed-v8/actor
```

The script verifies frozen inputs, builds focused tests against the selected product, runs plain and coverage tests in a separate execution directory through the evidence host, applies the whole-file coverage gate, and compares constructor-aware metadata. It rewrites `actor-*` records. It does not rebuild the product or regenerate the canonical caller or genuine runtime attempt. The older `FontStretchConverter/rerun.sh` is tied to its historical v7 source/caller freeze and is not the reproduction entry point for this value-family change.
