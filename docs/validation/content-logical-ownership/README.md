# Content ownership and nonvisual context validation

This increment adds operational ContentControl logical adoption, the canonical OnContentChanged override and actual adopted-content enumeration, inherited by UserControl. ContentPresenter copies presentation without acquiring logical ownership. FrameworkContentElement gains DataContext and its canonical typed event. See the [user guide](../../content-logical-ownership.md) for supported behavior and scoped lifecycle policies.

The baseline is published commit `4bddce8f64bcb5c93931a73d65fa02f9f9b0f562`. Final products are the immutable `final-026` six-family set. Final PresentationFramework SHA-256 is `72a2c4c06d8a1c4c0c655bb3b035cf96634086d06b9846f149e0d05c3e2fc9a1`; WindowsBase engine is `67dce135fdc8d6828d74ba825336915f2cadb2d306f7bc7f7ce78e2223c73a5c`. Product/source inventories identify all families, including unchanged Core and System.Xaml. No binaries are redistributed in this evidence folder.

## Execution and compilation

Checks ran on Debian 13.6, Linux 6.18.44 x64, .NET runtime 10.0.12 and SDK 11.0.100-rc.2.26504.105. Strict builds passed with zero warnings/errors. The recorded unit gates contain no failures or skips:

| Suite | Passed |
|---|---:|
| Core | 34 |
| WindowsBase | 131 |
| Presentation | 1,400 |
| SDK | 365 |
| Skia | 159 |
| Compatibility | 10 |
| Total | 2,099 |

Core34 uses the unchanged final Core bytes. WindowsBase131 reuses the frozen actor on the changed final engine. Presentation1400 includes 39 ownership cases and two first-subscription coercion/reparent cases. The SDK365, Skia159 and compatibility10 binaries are unchanged from the prior increment and execute in separate, fully inventoried final runtime copies.

The original nine logical-content and three nonvisual-context callers were compiled against signed Microsoft Windows desktop 10.0.13 reference assemblies without RPF references. All twelve return marker31 on the final runtime. The original context caller receives exactly five lifecycle events; a separate unchanged diagnostic confirms the restored initial null-to-owner-context event. Selected declarations check override slots, visibility, parameter names, oblivious annotations, event delegate identity and the actual facade forward. These checks establish the selected contract, not complete type or native WPF behavior.

The shared sample and dashboard compile with genuine Microsoft WPF Page/BAML tooling on Linux. Portable sample, dashboard, probe and instrumented native builds also pass. Native Windows and macOS execution, physical input and WPF theme/pixel equivalence remain pending. GitHub Actions credits are exhausted; these are local results.

## Rendering, allocation and lifetime

The sample and Rust/X11 native capture are identical 720×720 PNGs. Constructor-time checks confirm actual content ownership, enumeration, model context and resources before measure. Dashboard edits emit one notification on owner thread1 and change 934 pixels in each focused frame. Native owner/tick/close/finished IDs are all1; shutdown completes in 617ms without a deadline expiry. Visual review covers the added content frames; the larger catalog retains existing theme and control gaps.

Five first-frozen C# observers run 54 final cases in fresh processes. Ordinary property construction, untouched CC/UC and FCE construction, and warmed mutation/read paths preserve their measured baseline allocation. First content/template use adds 56B per fresh CC/UC. A provisional 128B context-pair regression becomes 0B after a PresentationFramework-only correction; all four retained FE/hidden-FCE cases measure 0B. All nine lifetime cases release retired content/replacements and their owners. Dedicated-thread rejection, exact callback/override counts and real allocation/GC controls pass. Elapsed ticks are diagnostic, without a CPU or native WPF speed claim.

## Retained controls and limits

The controlled coercion regression fails on the original test binary before the precise request-interest repair and passes on that same binary afterward. First-adoption event evidence retains the original four-event failure and unchanged five-event success. Earlier initialization fixtures assumed physical callbacks preceded logical initialization; their corrected event producers/membership checks retain final ownership, layout, initialization and exact-exception assertions. The first renderer replay omitted native Skia libraries; its DllNotFoundException is retained, and the unchanged actor passes with the matching libraries.

The two first-subscription tests explicitly enable inherited metadata. The original omitted-flag failures and comparative diagnostic remain preserved: framework metadata flag merging is a separate compatibility gap, and public WPF documentation allows explicit false overrides. The sample's pre-layout check uses actual Content because generated page name registration is another gap; the original FindName failure and exact lookup correction are retained. Neither gap is counted as completed here. The inventory remains 53 partial, 132 missing and none complete.

## Evidence map

- [protocol](protocol/README.md): the original actual-write certificates and prepared-publication prerequisite gates.
- [products](products/): strict builds, exact source/product hashes and independent source reviews.
- [presentation](presentation/): final1400, same-actor coercion control, precise corrections, original input hashes and runtime guards.
- [genuine](genuine/): original/final caller outcomes, references, selected declarations, first-event history and final WB131.
- [regression](regression/): final SDK/renderer/compatibility counters, unchanged actors, source/runtime inventories and the initial native-library setup error.
- [allocations](allocations/README.md): complete grouped observations, comparisons and guards for all five actors.
- [consumers](consumers/): shared-source builds, actual receipts, images, inputs and retained lookup diagnostic.

Ledgers intentionally retain original repository-root artifact paths. They are provenance records for the observed executions; those local binaries are not included. Reusable caller and observer instructions are in [ContentControlLogical](../../../validation/ContentControlLogical/README.md), [ContentContext](../../../validation/ContentContext/README.md), [DecoratorContent](../../../validation/DecoratorContent/README.md) and [ContentControlLogical.Measurements](../../../benchmarks/ContentControlLogical.Measurements/README.md).

Run `sha256sum -c files.sha256` from this directory to verify the packaged evidence bytes.
