# Independent composed-root descriptor review

This evidence checks the dependency-object descriptor feature integrated over `bc1c0a378514613b8ddf4792aff23d00b4f1ba38`, after the named-argument and nullable foundation corrections. It uses the actual root eighteen-product closure, including RPF.WindowsBase `5a584b1fad3a6f485e3b52515880b1cb2acc3683ac1d828147fa3c29f824d71c`, WindowsBase facade `16c97f577ffea6397646c625cabae24ae65beaff0277e6fa0c75aa437f4732f6`, and PresentationFramework `d64db9845313859e989895709ba6e1de41e3e81f62362ea6d432e6cee3bb1505`. Historical isolated-worker products are separate from this composed runtime.

## Source and public contracts

Read-only review confirms that descriptor interning uses a ConditionalWeakTable keyed by CLR Type, with double-checked creation under a reentrant lock. Base descriptors are created first, and no separate strongly rooted Type collection is introduced. Descriptor values naturally retain their represented Type while callers retain those descriptors. The new DependencyObject getter adds no instance storage.

The two metadata overloads delegate to the existing Type-based lookup. Derived metadata-cache admission now skips `Type.IsCollectible`, including closed generic types with collectible arguments. Explicitly registered metadata-owner retention remains intentional. Current `dp` named-argument headers, nullable boundaries, producer ordering and dispatcher behavior are preserved.

Fresh public-reference metadata checks of the actual root products confirm:

- All **12** canonical descriptor declaration rows match, with zero missing/additional exact rows and matching base, interfaces, type shape and facade forwarding.
- The new DependencyObject descriptor getter and both DependencyProperty metadata overloads match the selected canonical declarations.
- All **11** new method/accessor nullable rows match at every inspected position: **zero differing positions**. The wider nullable summary retains unrelated baseline differences; zero here applies only to these eleven rows.

These inspectors read pinned public WPF 10.0.13 reference declarations only. They do not read or execute Microsoft implementation bodies, and do not certify the complete WPF property system.

## Unchanged callers on actual private products

The original genuine WPF-reference operations DLL is `d6b567f32801040524c9d1105ae3d1f604e2f97f9d91b304a0eda356faf11230`. Its eight entries pass: hierarchy/identity/owner metadata plus seven construction, descriptor and lookup measurements.

The late nullable caller's physical source remains `17a1eabcd73304e565850848dd61fd0ddb846c7981b6fb0146387d8babb118bd`. Its frozen genuine DLL is `a0d86ce3ad03ace6618d7204f0bdcaa6079a41f4ded8bd9cb80b3711c98486f5`. Only `KnownBase`, which uses the valid Freezable hierarchy, is executed; the null-input methods remain compilation probes and are never invoked.

The new [SourceSdk project](../../../../validation/DependencyObjectTypes/SourceSdk/DependencyObjectTypes.SourceSdk.csproj) imports the actual RPF SDK props/targets, retains `UseWPF` and `net10.0-windows` as inputs, and produces portable net10.0 output. It links both unchanged physical callers. This wrapper was authored during root integration after product edits; the callers themselves were frozen before their relevant feature/annotation corrections. It builds strictly with **zero warnings/errors** in 5.20 seconds. Its actual binary is `557eed7e4dee5b4ca0b96d089c77441786fd843e7ff860b54efbc60b7755b1c9`; six resolved root DLL references are recorded. The existing plain `NullableCompatibility/Candidate` project uses Microsoft.NET.Sdk plus pinned references and is correctly described as a source-annotation check, rather than an RPF SDK import.

| Independent process | Result | Exit |
| --- | --- | ---: |
| Original genuine operations | Eight coherent entries; contract 31 | 0 |
| Frozen genuine nullable caller | KnownBase 31 | 0 |
| Actual root SDK nullable caller | KnownBase 31 | 0 |
| Actual root SDK operations | Eight coherent entries; contract 31 | 0 |

Each process explicitly verifies the actual FrameworkElement → DependencyObject implementation owner, the descriptor's private implementation owner, and canonical WindowsBase facade forwarding. Loaded paths, hashes, nondefault-context flags, before/after fixture hashes and numeric exits are retained. This verifies actual candidate execution rather than merely matching signatures or loading a host WindowsBase assembly.

## Allocation and lifecycle scope

The unchanged genuine operations DLL measures **120 B/op** for ordinary DependencyObject construction and **0 B/op** for all six warmed descriptor/property/metadata lookup paths. The freshly compiled SDK version reports the same allocations. Each uses 512 warmups and 8,192 measured operations on owner thread 1. These are actual root observations; elapsed ticks are diagnostic and no native WPF timing or CPU ranking is claimed. This observer does not report GC collection counts.

The root orchestrator separately compiled and ran the six added WindowsBase cases, covering fresh concurrent first requests, hierarchy, invalid inputs, owner-specific/read-only metadata, foreign-thread immutable lookup, and direct/closed-generic collectible-type release. The complete root 158 WindowsBase, 1,484 Presentation and 159 Skia cases passed, totaling 1,801 with zero failures/skips. Those parent-run suites are not independent additional cases in this bundle.

## Guards and reproduction

After all four private probes, **18** product files, **517** frozen producer inputs and **64** complete runtime files pass their hash checks. Caller sources and the three fixture binaries plus observer also pass guards. Compact declaration projections, nullable rows, execution receipts, SDK build/reference records and observer source are included; binaries, complete metadata dumps and runtime copies remain in ignored `artifacts/dependency-object-types-independent`.

Use the [fixture instructions](../../../../validation/DependencyObjectTypes/README.md) with matching guarded products. Original absolute paths in receipts identify those execution inputs. `files.sha256` hashes every curated payload in this directory except itself. Local Linux managed execution does not establish Windows/macOS runtime behavior or full WPF API/feature completion. No browser or Rust source changes and no GitHub Actions runs are part of this review.
