# FontWeightConverter validation

Historical converter-v6 status: **passed with genuine runtime execution blocked**. The frozen converter matches canonical declaration and nullable metadata; behavior is validated with public-source-guided assertions. Current `FontWeight` value-family behavior and constructor-aware attribute evidence are documented in the [value-family validation guide](../FontWeightValueParity/README.md). See the [behavior guide](../../docs/font-weight-converter.md).

## Evidence boundaries

| Evidence | Version and scope | Retained records |
| --- | --- | --- |
| Canonical public declarations | Microsoft.WindowsDesktop.App.Ref 10.0.13; converter signatures, names, flags, nullable attributes | `reference-declarations-sorted.json`, `product-declarations-sorted.json`, `product-declaration-diff.txt`, `reference-metadata.json`, `product-metadata.json` |
| Converter discovery | Historical `TypeConverterAttribute` blob on `FontWeight`; constructor overload was not compared | `reference-discovery-attribute.json`, `product-discovery-attribute.json`, `product-discovery-diff.txt` |
| Genuine runtime attempt | PresentationCore 10.0.12; blocked before converter construction | `oracle.json`, `oracle.stderr`, `provenance.json` |
| SOURCE GUIDANCE | Public MIT WPF v10.0.0 C# `FontWeightConverter.cs` and `FontWeights.cs`, authorized for this revision | `upstream-source.sha256`, `source.json`, `source-tests.log`, `provenance.json` |
| Genuine public resources | Embedded managed error strings only | `genuine-resources.json` |
| Canonical caller replay | Unchanged caller compiled against the canonical reference, then executed against product | `caller-freeze.sha256`, `reference-caller-product.json` |
| Actual product caller replay | Caller compiled against the actual product, then executed against the same actor | `product-caller-product.json` |

All record names above are relative to [records](records/). Public source provenance is recorded in [provenance.json](records/provenance.json); retained upstream files are under `artifacts/font-converters-composed-v6/`. Attribution is retained in the product source. Declaration metadata and managed resource extraction do not inspect Microsoft binary method bodies.

The genuine 10.0.12 actor has SHA-256 `a0ce98a232c65ed2b9f9af58b39359a6016066afd62e85ecfd745da202f0b01b`. Its DirectWriteForwarder module initialization requires `api-ms-win-crt-heap-l1-1-0.dll`, unavailable on this Linux host. `oracle.json` therefore contains no observation rows. Public-source guidance and extracted public resource strings are not genuine runtime observations, and this validation makes no genuine runtime parity claim.

The historical declaration scope covers `FontWeightConverter` and the serialized discovery-attribute blob on `FontWeight`. That blob-only checker missed the difference between `TypeConverterAttribute(string)` and `TypeConverterAttribute(Type)`; it did not prove constructor-overload equality. Current `FontWeight` uses the canonical Type overload, verified by constructor-aware metadata comparison. The current value family is a plain struct implementing only `IFormattable`, with canonical numeric hashes, operators, aliases, and formatting; see the [current behavior guide](../../docs/font-weight.md). The old record-struct and formatting limitations describe this frozen historical actor, not the current product. Raw receipts, fixture/source freezes, and older snapshots remain unchanged.

## Frozen product and results

The historical converter-v6 actor is `artifacts/font-converters-composed-v6/actor/PresentationCore.dll`:

- SHA-256: `f4ba3b31bec077c7eab1c296eb5a17b344902f6d39546a2cfe723023aad523b1`
- MVID: `34154692-07a1-4d1d-8888-2761fe24267c`
- Converter source SHA-256: `1cc4ee76ad3751584ba1a943d54bf52e6de9274f9c52ff5d861e51409615ac47`

The retained strict build log, [pc-build.log](../../artifacts/font-converters-composed-v6/pc-build.log), records a successful PresentationCore build with **0 warnings, 0 errors, 24.78 seconds**.

Both compiled callers return `ExtraLight|350|System.Windows.FontWeight FromOpenTypeWeight(Int32)`. Their receipts bind the result to the actor hash and MVID. The unchanged canonical caller hash is `09e01290c39a0f22018750a3cbcb4424d40bd7b6a3ff07bb85925d7561898dda`; the actual product caller hash is `c53badd77d15639122fe89ea6fc831b21f41da0a151d548c115a6c1b515ab016`.

The root independently reran the focused test against this actor. Its retained [run.log.gz](records/root/run.log.gz) records the test result; [root-coverage-runtime.json](records/root/root-coverage-runtime.json) records **2,798 source-guided public actions**. The matrix covers discovery, conversion capabilities, aliases and casing, culture and custom signs, null and unsupported values, invalid tokens, descriptor construction and invocation, every valid weight from 1 through 999, and malformed names. The focused test asserts source-guided expectations over that matrix; the action count is not a count of genuine oracle matches.

[The root coverage receipt](records/root/root-coverage-receipt.json) passes the 98% gate with **43/43 executable lines and 112/112 branches, both 100%**. [coverage-manifest.json](records/coverage-manifest.json) selects the whole `src/RPF.PresentationCore/FontWeightConverter.cs` file. The denominator includes executable source reported by the collector; non-executable declarations, comments, and the discovery attribute do not enter it. The earlier [root-coverage-receipt.json](records/root-coverage-receipt.json) also reports those counts. The independent root rerun retains its report as [coverage.cobertura.xml.gz](records/root/coverage.cobertura.xml.gz).

The plain and coverage runs retain prelaunch, runtime, and restoration receipts in `root-plain-*` and `root-coverage-*`; the independent root rerun retains its own copies under [records/root](records/root/). The evidence host verifies actor path, hash, and MVID, executes from a separate directory, and checks that the collector restored pinned inputs after collection. The after receipts report restoration. [validation-summary.json](records/validation-summary.json) summarizes the evidence; the raw receipts define its scope. [records/product-build](records/product-build/) retains compressed PresentationCore and PresentationFramework build logs, source and dependency preservation checks, and the frozen actor hashes.

## Rerun

From the repository root, with the retained actor, built validation executables, coverage gate, and `/workspace/toolchains/dotnet/dotnet` available:

```bash
bash validation/FontWeightConverter/rerun.sh
```

The script copies the frozen actor into `artifacts/font-converters-composed-v6/fontweight-root-execution`, runs the focused test through the evidence host with coverage, and applies the whole-file coverage manifest. It rewrites the `root-coverage` records. It does not rebuild the product, rerun the blocked genuine actor, or regenerate canonical metadata and compiled-caller evidence.
