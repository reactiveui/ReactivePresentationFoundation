# Diagnostic event carrier validation — 18 October 2026

This record admits two passive WPF diagnostic payloads: `System.Windows.Diagnostics.VisualTreeChangeEventArgs` in `PresentationCore` and `System.Windows.Diagnostics.StaticResourceResolvedEventArgs` in `PresentationFramework`. The result covers their storage behavior and exact managed contract on Linux. It does not claim a visual-tree notification producer, static-resource tracing pipeline, native integration, or Windows execution.

## Accepted contract

| Type | Construction | Publicly readable values |
| --- | --- | --- |
| `VisualTreeChangeEventArgs` | Public `(DependencyObject parent, DependencyObject child, int childIndex, VisualTreeChangeType changeType)` | `Parent`, `Child`, `ChildIndex`, `ChangeType` |
| `StaticResourceResolvedEventArgs` | Internal `(object targetObject, object targetProperty, ResourceDictionary rd, object key)` | `TargetObject`, `TargetProperty`, `ResourceDictionary`, `ResourceKey` |

Both types are public, unsealed `EventArgs` subclasses. Their properties have public getters and private setters. The implementation stores every input directly: reference identity and null are retained, signed indexes and undefined enum values are preserved, and the static-resource carrier performs no resource lookup or cloning. The parameterless internal constructor in generated reference C# for `StaticResourceResolvedEventArgs` is a reference-assembly placeholder; the retained genuine implementation source establishes the four-parameter internal constructor.

## Root verification

The root ran all gates against final source hashes `4a46842e…` and `895d40d…`. Before/after input manifests are identical.

| Gate | Result |
| --- | --- |
| Strict owners, `net8.0` | `PresentationCore` and `PresentationFramework` built; 0 warnings, 0 errors |
| Strict owners, `net9.0` | `PresentationCore` and `PresentationFramework` built; 0 warnings, 0 errors |
| Strict owners, `net10.0` | Both owners and focused fixture built; 0 warnings, 0 errors |
| Strict owners, `net11.0` | `PresentationCore` and `PresentationFramework` built; 0 warnings, 0 errors |
| Focused tests | 10 discovered, 10 passed, 0 failed, 0 skipped |
| Whole-file coverage | 20/20 executable lines; 0/0 branches (N/A); pass at the 98% gate |
| `VisualTreeChangeEventArgs` coverage | 10/10 executable lines; 0/0 branches (N/A) |
| `StaticResourceResolvedEventArgs` coverage | 10/10 executable lines; 0/0 branches (N/A) |
| Runtime metadata | Both candidate contracts raw-equal to genuine WPF runtime metadata |
| Reference metadata | Diagnostic normalization exact; retained raw differences are source-vs-REF compiler artifacts described below |

The coverage collector left both owner DLL/PDB pairs byte-identical. The focused test source hashes are `eec771b7…` and `7a5e447b…`; the isolated project hash is `2dd31b0a…`.

## Metadata result

The full metadata extractor compared all declared public and protected constructors, methods, properties, accessors, parameters, nullability states, attributes, flags, and virtual-slot data.

Both candidates are raw-exact against genuine WPF 10.0.13 runtime assemblies. The runtime actors are `PresentationCore.dll` `0e605ccc…` and `PresentationFramework.dll` `c6950a0d…`.

Generated reference assemblies omit compiler-generated getter attributes from all four properties on each type. The reference projection also reports `Unknown` write-nullability for the two value-typed `VisualTreeChangeEventArgs` properties, while implementation reflection reports `NotNull`. Those are the only reference differences. The retained diagnostic projection removes only those known compiler artifacts and is byte-exact to the reference projection. Current candidate contract JSON is byte-exact to the earlier candidate contract used to construct that projection; the checksum chain is retained with the raw extracts. Pinned genuine references are `PresentationCore.dll` `bea140c0…` and `PresentationFramework.dll` `bc08e2cd…`.

## Source authority and layout

The source authority is dotnet/wpf commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`, corresponding to WPF 10.0.13. Complete affected implementation files, focused reference excerpts, and the upstream MIT license are retained under [`validation/DiagnosticCarriersParityV3607/Guidance`](../../../validation/DiagnosticCarriersParityV3607/Guidance/README.md). The v3607 path is retained because it is the provenance path embedded in the admitted production sources. The executable fixture is separately retained under [`validation/DiagnosticCarriersParityV3640`](../../../validation/DiagnosticCarriersParityV3640/README.md).

Raw root evidence is under [`Evidence/root-v3770`](Evidence/root-v3770/): bounded build/test/metadata receipts, full logs, TUnit JSON/HTML reports, complete Cobertura XML, aggregate and per-file coverage receipts, actor hashes, input guards, genuine actor manifests, raw reference/runtime/candidate extracts, and the normalization checksum chain. [`Evidence/review-v3721`](Evidence/review-v3721/) retains the independent source review that required the previously absent provenance material. [`Guidance`](Guidance/) is the documentation packet's immutable copy of that authority.

## Scope limits

These types are payload storage only. Constructing `VisualTreeChangeEventArgs` does not change a visual tree. Ordinary consumers cannot construct `StaticResourceResolvedEventArgs`; they can only inspect an instance supplied by another component. No producer event, visual-tree observer, static-resource resolver, diagnostics switch, dispatch ordering, native backend behavior, or Windows WPF execution was included in this admission.
