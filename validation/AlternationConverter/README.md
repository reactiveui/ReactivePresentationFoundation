# AlternationConverter validation

This fixture validates the bounded public contract of [`AlternationConverter`](../../src/RPF.PresentationFramework/AlternationConverter.cs). The [consumer guide](../../docs/alternation-converter.md) describes its collection and conversion behavior. These checks do not establish binding integration, XAML loading or general PresentationFramework parity.

## Reference and oracle

[Canonical metadata](records/canonical-metadata.json) and [XML declarations](records/canonical.xml) come from Microsoft.WindowsDesktop.App.Ref **10.0.13**. The public, inheritable class implements `IValueConverter`, has a public parameterless constructor, `[ContentProperty("Values")]`, a getter-only `IList Values` property and nullable-oblivious public signatures. The conversion input parameter is named `o`; there is no `ValueConversionAttribute`. The [product metadata](records/product/product-metadata.json) matches exactly, including the effective nullable state; [metadata.diff](records/product/metadata.diff) is empty.

[Provenance](records/provenance.json), [genuine metadata](records/genuine-metadata.json), [prelaunch pins](records/genuine-prelaunch.json) and [oracle observations](records/oracle.json) retain the separate genuine lane. Its oracle is the unmodified official Microsoft.WindowsDesktop.App.Runtime.win-x64 **10.0.12** managed PresentationFramework assembly, run in a private `AssemblyLoadContext` with `COMPlus_ReadyToRun=0`. Only public observations and metadata were used; implementation bodies and private fields were not inspected. No native initializer blocked these probes. The selected public metadata agrees with canonical 10.0.13, but the runtime evidence does not establish 10.0.13 runtime parity.

All **123 behavior rows** match the [actual-product observations](records/product/product-probe.json). They cover collection identity, independent per-instance ownership and mutations; empty lists; noninteger and null input; negative and extreme `Int32` indices; reference-preserving selection; reverse lookup of null, duplicates, equal objects and sentinel values; throwing equality; and ignored target type, parameter and culture. Sentinel labels are normalized through `ReferenceEquals` against each assembly's public `DependencyProperty.UnsetValue`, preserving same-reference observations. The selected [oracle rows](records/product/oracle-rows.json) and [product rows](records/product/product-rows.json) have an empty [diff](records/product/probe.diff).

The [caller](Caller/Contract.cs) was compiled solely against canonical 10.0.13 PresentationFramework and WindowsBase references and frozen after genuine execution. The identical caller returns **41** against the [official runtime](records/genuine-caller.json), the [product before collection](records/product/product-caller.json) and the [product after collection](records/product/product-caller-after.json). Host output records private-context assembly owner paths, MVIDs and SHA-256 values, including the actual WindowsBase facade and RPF.WindowsBase implementation.

## Actual product and independent review

The shared snapshot is `artifacts/presentation-converters-composed-v5/actor`. Its retained [strict PresentationFramework build](records/product-build/build.log.gz) succeeded in **42.66 seconds**, with **0 warnings and 0 errors**. The [source inventory](records/product-build/sources-before.sha256), [post-build source check](records/product-build/sources-after-check.txt) and [actor hashes](records/product-build/actor.sha256) retain the build identity. The product DLL SHA-256 is `bdc57d0f575742ada19dd80a814b1dfa4a059f0b2240750e8598ce13e2952c55`, with MVID `c5f4d77c-1cc4-4f1f-962f-207c985eb545`. The unchanged canonical caller SHA-256 is `6723002080b46ab6438a2a05d4fb722f7f5b470ff3ddee1e1d1e1bdbd6ae3359`.

[Product result](records/product/result.json) records **1/1 passing focused tests**, both under coverage and in the plain run after verified restoration. Whole-file coverage is **9/9 executable lines and 6/6 branches, 100% each**. The report selects the entire new `AlternationConverter.cs`, without line ranges, exclusions, source-linked product substitution or report merging. The [raw coverage report](records/product/coverage.cobertura.xml.gz) is retained with deterministic gzip compression; the [plain test report](records/product/plain-tests.json) records the loaded product path and MVID.

Root independently reran the same fixture against that snapshot in `artifacts/alternation-converter-v5/root-review`: exact metadata and all 123 rows matched, the unchanged caller returned 41 before and after collection, focused tests passed 1/1 in collector and plain runs, and whole-file coverage again reached 9/9 lines and 6/6 branches. The retained [root run log](records/root/run.log.gz), [coverage receipt](records/root/coverage-receipt.json), [single raw report](records/root/coverage.cobertura.xml.gz), [restoration checks](records/root/collector-restoration.log) and [post-collection caller result](records/root/product-caller-after.json) record that independent review separately from the actor evidence.

## Collector lifecycle and replay

[run-product.sh](run-product.sh) pins the actor and validation executables before launching probes. It builds focused tests against the supplied actual actor DLLs, checks that their copied PresentationFramework DLL/PDB match the actor, then pins all focused DLL/PDB files. Instrumentation temporarily changes copied bytes during coverage collection; those instrumented bytes are not claimed to retain pristine hashes. After collection, the script verifies restoration of every pinned focused DLL/PDB and unchanged source actor DLL/PDB before the plain test and unchanged caller run. [Prelaunch pins](records/product/prelaunch.json), [collector pins](records/product/collector-before.sha256) and [focused pins](records/product/focused-before.sha256) retain the byte identities.

With the canonical caller, probe, host, metadata tool and coverage helper already built, replay from the repository root using a fresh evidence directory:

```sh
validation/AlternationConverter/run-product.sh \
  artifacts/presentation-converters-composed-v5/actor \
  artifacts/alternation-converter-v5/fresh-review
```

This script builds only the focused validation project; it consumes the product snapshot. It compares public metadata and oracle rows, verifies the collector lifecycle, gates coverage for the whole product file, then reruns the plain test and unchanged caller. This documentation update read existing source and evidence only; it ran no builds, tests or coverage.
