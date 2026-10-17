# Int32Collection conversion validation — 2026-10-17

The actual .NET 10 PresentationCore conversion owners pass strict metadata comparison and ten source-guided invariant cases. **Genuine behavior parity remains HOLD:** the original genuine attempt blocked all thirteen availability probes in native initialization and its full `Run` failed before a behavior matrix. Host failures are not API goldens; this bundle claims no genuine replay or complete collection parity.

| Check | Recorded result | Retained evidence |
| --- | --- | --- |
| Strict Release PresentationCore net10.0 build, v300 | PASS, 0 warnings, 0 errors, 35.02 seconds | `evidence/int32-conversion-v300/build.log` |
| Build source guards | PASS, unchanged | Same directory, before SHA256 and after checks |
| Actual metadata, v302 | PASS, ten declared member rows, no differences, no owner exemptions | `evidence/int32-conversion-v302/metadata-actual.json.gz`, `metadata-comparison.json` |
| Actual unfiltered TUnit collection, v306 | One test passed, ten named source-guided cases passed; 4s 649ms | `evidence/runtime/run-tunit.stdout.txt`, `run-audit.json` |
| Converter whole file | 10/10 lines, 12/12 branches | `evidence/runtime/coverage-gate.json` |
| Serializer whole file | 6/6 lines, 4/4 branches | Same gate |
| Aggregate two whole new files | 16/16 lines, 16/16 branches, 100% each | Same gate; required threshold 98% for both dimensions jointly and per file |
| Paired PE/PDB executable start lines | Every start line represented, none uncovered | Same gate |
| Two existing-collection discovery attributes | N/A executable coverage; PE constructor/type arguments, paired source hashes and no overlapping executable span verified | Same gate, declaration lines 7 and 8 |
| Independent identity and restoration | PASS; full recursive bytes/SHA/MVID before/after, independent actor during collection, loaded path/in-memory MVID, source inventories and live kernel lineage | Runtime manifest, audit, process-tree and restoration receipts |
| Focused and launcher builds, v304 | PASS, 0 warnings/errors; 7.56 and 4.93 seconds | `evidence/int32-conversion-v304/` |
| Metadata helper, v290 | Canonical twice byte identical; both strict comparison modes, all 51 controls independently rejected in both modes, five unsupported selectors and hash-pin control PASS | `evidence/metadata-helper/` |
| Genuine attempt, v292 | Thirteen native-initialization BLOCKED probes; full entrypoint FAILED before matrix | `evidence/genuine-blocked/` original envelopes and guards |

The ten rows are five per conversion owner: a public parameterless constructor and four overrides. The converter is sealed; the serializer is unsealed. Canonical JSON SHA-256: `e9367d59d6baac10c80a5c815474fcf0da1f0ac0def4c23f91a442b9eb734f1a`; immutable scope SHA-256: `4f8e99a457ce34a36243f3f6b1561169a3cf36b4fa757feafb6f375c4d670ab1`. The two collection discovery attributes have separate actual-PE evidence; the collection's remaining API is outside the ten-row metadata helper.

## Actor, provenance and limits

Actual actor: `/workspace/scratch/int32-conversion-v302/actor`; runner and launcher: `/workspace/scratch/int32-conversion-v304/`. PresentationCore DLL SHA-256 is `62c4fa5cb84e43428fcea65ad6efb97a4ad006b265d63ea5a869b9bccf56590f`, MVID `0028f98f-475e-47b1-8183-3758a331c750`; paired PDB SHA-256 is `6e68d36d145440d3dd94bd5acf807cb4bb538528ad6f33307f81beb94e667bd7`. Final v306 collection captures the final harness, including the standalone gate's generated-regex compilation correction. Earlier preparer manifests describe historical preparation, not current acceptance.

One unfiltered TUnit test invokes ten separately named cases; these are not ten TUnit tests or genuine corpus observations. Cases cover discovery, inherited capabilities, ordinary integers/bounds, fresh mutable parse results, failures, converter and serializer cultures, empty/frozen values, round trips, null/wrong-type paths, base delegation, InstanceDescriptor behavior and forbidden application callbacks. The entire unfiltered collection's 17,631 lines/10,165 branches are unenforced context, not assembly-wide acceptance.

The existing collection changed only by its two discovery attributes, as separately reviewed by root. Its parser still uses `Split(RemoveEmptyEntries)`, with known differences from upstream `TokenizerHelper`; malformed separators and Unicode whitespace remain outside accepted invariants. Formatter, Freezable and context dependencies are only supported by the bounded exercised paths. No clean-main, whole-collection, all-TFM, Windows runtime, package or complete XAML behavior acceptance follows.

`inputs/guidance/` preserves the upstream v10.0.0 tag-addressed sources, SHA256 pins, MIT license and provenance. These are source guidance, not executed Microsoft behavior. WindowsDesktop 10.0.13 reference metadata supplies declaration authority. The genuine envelope retains the DirectWriteForwarder module-load failure rooted in missing `api-ms-win-crt-heap-l1-1-0.dll`; none of its recursive loader exceptions are promoted to expected conversion outcomes.

## Retention and reproduction

All runtime receipts, actual metadata, builds, guards and original blocked envelopes are retained byte for byte or gzip-compressed without changing their uncompressed bytes. `inputs/scoped-sources.tar.gz` contains exactly the two new conversion files and existing collection with deterministic archive metadata. `inputs/scoped-sources.sha256` verifies those live source bytes. Helper controls and every reproduction output are retained in `evidence/metadata-helper/all-controls-and-reproduction.tar.gz`; selected receipts are also directly accessible beside it.

The full unchanged unfiltered Cobertura stays external at **`/workspace/scratch/int32-conversion-v306/results/coverage.cobertura.xml`**, SHA-256 `c01e3a977db0b2d750ddf76c3ec9a946a9235981ba25897503b805624316d219`. The gate independently records this path/hash. Re-running it requires this external report and original paired actor DLL/PDB; the compact bundle alone is insufficient. Original v306 receipts/results, v302 actor, v304 runner/launcher, v290 helper reproduction and v292 genuine closure remain at their recorded external paths.

Run `sha256sum -c SHA256SUMS` from this directory to verify retained files. Run `sha256sum -c docs/validation/int32-collection-conversion-2026-10-17/inputs/scoped-sources.sha256` from the repository root to verify scoped live sources. `evidence/uncompressed-originals.sha256` records original absolute paths/hashes; raw receipts retain run-specific paths. Reproduce only in fresh external directories following the [actual harness](../../../validation/Int32CollectionConversionActualV294/README.md), [strict metadata helper](../../../validation/Int32CollectionConversionMetadataV290/README.md) and [genuine preparation](../../../validation/Int32CollectionConversionParityV287/README.md). See the [consumer guide](../../int32-collection-conversion.md).

This documentation curation ran no build, test or harness and changed no product source, frozen oracle or validation implementation. Runtime source-inventory receipts describe the captured run before these subsequent README edits.
