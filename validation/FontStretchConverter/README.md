# FontStretchConverter validation

Historical v7 status: **converter tests passed with genuine runtime execution blocked**. Converter declarations matched the canonical reference; behavioral assertions used public-source guidance. The attribute constructor was not checked by the historical payload-only comparison. See the [converter guide](../../docs/font-stretch-converter.md) and [current value-family validation](../FontStretchValueParity/README.md). Raw historical records remain unchanged.

## Evidence boundaries

| Evidence | Version and scope | Retained records |
| --- | --- | --- |
| Canonical declarations | Microsoft.WindowsDesktop.App.Ref 10.0.13; converter signatures, parameter names, flags, nullable oblivious metadata | `reference-metadata.json`, `reference-declaration-sorted.json`, `actor-metadata.json`, `actor-declaration-sorted.json`, `actor-declaration.diff` |
| Historical converter discovery | Serialized `TypeConverterAttribute` payload on `FontStretch`; constructor overload not checked | `reference-typeconverter-attribute.json`, `actor-typeconverter-attribute.json`, `actor-typeconverter-attribute.diff` |
| Genuine runtime attempt | PresentationCore 10.0.12; construction blocked before observations | `oracle-runtime-10.0.12.json`, `oracle-runtime-10.0.12.stderr` |
| SOURCE GUIDANCE | Public MIT WPF v10.0.0 C# converter and named stretches | `upstream-FontStretchConverter-v10.0.0.cs.txt`, `upstream-FontStretches-v10.0.0.cs.txt`, `upstream-LICENSE.TXT`, `upstream-source.sha256` |
| Genuine managed resources | Embedded error strings only | `genuine-resources.json` |
| Canonical caller replay | Unchanged caller compiled against the canonical reference and executed against product | `frozen-caller.sha256`, focused test receipts |

Record names above are relative to [records](records/). Public upstream sources are [FontStretchConverter.cs](https://raw.githubusercontent.com/dotnet/wpf/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/FontStretchConverter.cs) and [FontStretches.cs](https://raw.githubusercontent.com/dotnet/wpf/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/FontStretches.cs). Retained copies and the MIT license are pinned by [upstream-source.sha256](records/upstream-source.sha256); attribution is retained in the product converter.

The genuine 10.0.12 PresentationCore actor has SHA-256 `a0ce98a232c65ed2b9f9af58b39359a6016066afd62e85ecfd745da202f0b01b`. Native module initialization requires `api-ms-win-crt-heap-l1-1-0.dll`, unavailable on this Linux host. The attempt produced **zero behavior observations**. Public source guidance from v10.0.0 and extracted resource strings do not establish 10.0.12 runtime equivalence. Declaration metadata and managed resource extraction do not inspect Microsoft binary method bodies.

The historical declaration scope covered `FontStretchConverter` and the serialized discovery attribute payload on `FontStretch`. Its payload-only comparison could not distinguish the string and Type constructors, which produced identical payload bytes for this local type name. Current constructor-aware metadata establishes canonical `TypeConverterAttribute(Type)` and the product uses `typeof(FontStretchConverter)`. The earlier record struct and missing named-property limitations have since been resolved by the [current FontStretch value-family change](../../docs/font-stretch.md), whose evidence is retained separately. All nine public factory widths were handled locally by the historical converter.

## Historical frozen product and results

The selected actor is `artifacts/font-stretch-composed-v7/actor/PresentationCore.dll`:

- SHA-256: `6c774a5a4fc50f6a0e183e8f92968b287fef2ad346a16d85f16ec28dd31454b8`
- MVID: `59f8436c-7bef-4a7b-91da-239f31eb8219`
- Converter source SHA-256: `5a5a1936c31ab6aa5005c4aab6cd492a02076254b2cae7ac890de0d91e5e7813`

Retained strict builds succeeded with **0 warnings and 0 errors**: [PresentationCore](../../artifacts/font-stretch-composed-v7/pc-build.log) in **32.30 seconds**, and [PresentationFramework](../../artifacts/font-stretch-composed-v7/pf-build.log) in **63.86 seconds**. [records/product-build](records/product-build/) retains the build evidence and frozen input checks.

The root independently reran the focused tests against this actor: **8/8 passed**. [records/root](records/root/) retains the independent run evidence; the earlier actor run is retained in [actor-plain.txt](records/actor-plain.txt). The [public matrix](records/actor-public-matrix.json) records **2,532 source-guided public actions**. It covers discovery, capabilities, canonical names and the Medium alias, casing, cultures and custom signs, numeric parsing, invalid tokens and types, all nine widths, and descriptor construction and invocation. The action count is not a count of genuine oracle matches.

The [independent root coverage receipt](records/root/root-coverage-receipt.json) passes the 98% gate with **23/23 executable lines and 24/24 branches, both 100%**. The earlier [root receipt](records/root-coverage-receipt.json) and [actor receipt](records/actor-coverage-receipt.json) report the same counts. [coverage-manifest.json](records/coverage-manifest.json) selects the entire converter file. Non-executable declarations, comments, and the discovery attribute do not enter the coverage denominator.

Prelaunch and after-run receipts bind execution to the selected actor path, hash, and MVID and verify restoration after coverage collection. Actor receipts use `actor-plain-*` and `actor-coverage-*`; independent root receipts are retained under [records/root](records/root/). Source, caller, and validation hashes are retained in `frozen-source.sha256`, `frozen-caller.sha256`, and `frozen-validation.sha256`.

## Historical rerun

This script remains tied to the historical v7 actor and frozen source/caller inputs. Current source changes can invalidate its frozen-input checks; it is not the reproduction entry point for the value-family correction. Use the [current validation guide](../FontStretchValueParity/README.md) for v8 reproduction.

For historical replay, from the repository root, with matching frozen v7 inputs, built Evidence and Probe executables, coverage gate, and `/workspace/toolchains/dotnet/dotnet` available:

```bash
bash validation/FontStretchConverter/rerun.sh artifacts/font-stretch-composed-v7/actor
```

The script verifies the frozen source and caller, builds the focused tests against the selected product, copies tests and actor to a separate execution directory, runs plain and coverage tests through the evidence host, applies the whole-file coverage gate, and captures the public matrix. It rewrites `actor-*` records. It does not rebuild the product or regenerate canonical metadata or the blocked genuine runtime attempt.
