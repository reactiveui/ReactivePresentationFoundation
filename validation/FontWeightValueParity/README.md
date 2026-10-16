# FontWeight value-family validation

Retained status: **guarded product checks passed; genuine native WPF execution blocked**. This slice covers `System.Windows.FontWeight` and `FontWeights`. See the [behavior guide](../../docs/font-weight.md).

## Authority and retained records

All record links below are relative to [records](records/).

| Evidence | Scope | Records |
| --- | --- | --- |
| Canonical metadata | Microsoft.WindowsDesktop.App.Ref 10.0.13; two public types | [canonical-metadata.json](records/canonical-metadata.json), [actual-metadata-comparison.json](records/actual-metadata-comparison.json), [actual-metadata-equality.json](records/actual-metadata-equality.json) |
| SOURCE GUIDANCE | Official public MIT WPF v10.0.0 FontWeight.cs and FontWeights.cs | [provenance.txt](records/source-guidance/provenance.txt), [source files and license](records/source-guidance/), [source-metadata-equality.json](records/source-metadata-equality.json) |
| Frozen canonical caller | Compiled once against canonical reference API, replayed unchanged against source subset and product | [genuine-caller-frozen.sha256](records/genuine-caller-frozen.sha256), [source-genuine-caller.json](records/source-genuine-caller.json), [actual-genuine-caller.json](records/actual-genuine-caller.json), [actual-genuine-caller-equality.json](records/actual-genuine-caller-equality.json) |
| Guarded actor execution | Prelaunch snapshots, loaded paths/MVIDs, post-collection restoration | [prelaunch-manifest.json](records/prelaunch-manifest.json), [runtime-check.json](records/runtime-check.json), [post-collection-restoration.json](records/post-collection-restoration.json) |
| Focused test and coverage | Six unfiltered tests; both whole changed files | [actual-focused.log.gz](records/actual-focused.log.gz), [coverage.cobertura.xml.gz](records/actual-focused/coverage.cobertura.xml.gz), [actual-summary.json](records/actual-summary.json) |
| Scope and source freeze | Validation limits and unchanged source inputs | [validation-scope.json](records/validation-scope.json), [sources-frozen.sha256](records/sources-frozen.sha256), [sources-after-check.txt](records/sources-after-check.txt) |

The constructor-aware metadata comparison includes attribute constructor signatures and blobs, public member and parameter names, flags, interfaces, and NRT attributes. It verifies the canonical `TypeConverterAttribute(Type)` overload. The earlier converter-only check compared raw blobs and could not distinguish that overload from `TypeConverterAttribute(string)`; its historical receipts remain unchanged. Sequential layout flags and packing match. Reference `ClassLayout` size 1 is retained as reference-stub metadata and is explicitly excluded from size equality. The product's tested size 4 follows the public C# integer-storage guidance.

Genuine PresentationCore **10.0.12** execution is blocked on Linux before useful observations by native module initialization requiring `api-ms-win-crt-heap-l1-1-0.dll`; the earlier attempt is retained in [converter records](../FontWeightConverter/records/oracle.json). Behavioral expectations follow the official public MIT v10.0.0 C# source, with its URLs, original license, SHA-256 values, and product attribution retained. Metadata extraction does not inspect Microsoft binary method bodies. Neither source-subset execution nor actual product replay establishes genuine native WPF runtime parity.

## Guarded acceptance and actor

The selected composed actor is `artifacts/font-values-composed-v8/actor/PresentationCore.dll`:

- SHA-256: `ddda71e9b13c062d059cc75fd4b26dc57419e9200c275d25d681f79b18fa0296`
- MVID: `a5e3ee8e-8da2-44ce-8fcb-695b6898c43a`

The strict product builds passed with **0 warnings and 0 errors**: [PresentationCore](../../artifacts/font-values-composed-v8/pc-build.log) **40.28 seconds** and [PresentationFramework](../../artifacts/font-values-composed-v8/pf-build.log) **72.10 seconds**. [records/product-build](records/product-build/) retains build and preservation evidence.

The guarded run passes **6/6 tests**, with no failures or skips. It exercises every valid weight 1–999, default Normal, numeric hashes, all 16 named properties, comparison differences, all six operators, typed/object equality, invalid ranges, culture/provider formatting, and declaration/nullability/layout checks. The unchanged canonical-reference-compiled caller produces **1,000 rows** equal between source subset and product; the word “canonical” describes compilation authority, not a genuine runtime oracle.

Whole-file coverage is **47/47 executable lines and 28/28 branches (100% each)**, passing the 98% gate for both `src/RPF.PresentationCore/FontWeight.cs` and `FontWeights.cs`, without ranges or exclusions. The denominator consists of executable code reported by the collector, not non-executable declarations or comments.

The Evidence launcher compares original actor and caller DLL/PDB inputs to runner copies, then freezes **131 original and runner DLL/PDB files** in the prelaunch manifest. The mandatory test type initializer verifies the manifest hash and absolute loaded paths/MVIDs for PresentationCore, canonical caller, and test runner. Instrumented runner bytes are not hash-compared during collection. After collection, all 131 captured DLL/PDB files must match their original hashes/MVIDs, and the manifest must remain unchanged. Restoration passed.

The root independently reran the guarded checks; its execution log is [root-font-weight-value-review-v8.log](../../artifacts/root-font-weight-value-review-v8.log), with retained copies under [records/root](records/root/). The initial unguarded run remains under [records/unguarded-preflight](records/unguarded-preflight/) and is **not acceptance evidence**. Frozen source/caller hashes and older converter snapshots remain historical evidence for their own actors.

## Rerun

With the retained actor and built validation tools available, run from the repository root:

```bash
bash validation/FontWeightValueParity/run-actual.sh /workspace/ReactivePresentationFoundation/artifacts/font-values-composed-v8/actor
```

This checks source/caller pins, compares canonical metadata, replays the frozen caller, builds the guarded focused test and evidence launcher, collects whole-file coverage, and verifies restoration. It overwrites the active records; preserve an independent copy when retaining a review rerun. It does not build the product or retry genuine native WPF execution.

RichXaml/RichHtml alias parsing belongs to a separate consumer validation; these results cover the value family only.
