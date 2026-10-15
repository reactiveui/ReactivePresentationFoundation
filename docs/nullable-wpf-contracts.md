# Nullable contracts at WPF extension points

Ordinary WPF application and library source can fail an RPF SDK substitution even when CLR signatures match. With nullable analysis enabled and warnings treated as errors, stronger or different annotations on an interface or virtual member can reject an existing implementation, override or caller.

This change preserves the pinned Microsoft WPF 10.0.13 nullable contract at selected foundation boundaries. WPF leaves these reference positions **oblivious**: it does not declare either a nullable or a non-null static contract. RPF now preserves that state. Existing WPF callers keep their source, nullable settings and warning policy.

| Boundary | Compatibility restored |
| --- | --- |
| `Freezable.CreateInstanceCore`, including extensible `DoubleAnimation`, `MediaPlayer` and `MediaTimeline` overrides | Nullable annotated user overrides compile as they do against WPF |
| `MarkupExtension.ProvideValue` | Both service-provider input and result annotations retain WPF's contract |
| `IUriContext.BaseUri` | Ordinary property implementations and callers compile unchanged |
| `PropertyMetadata.OnApply` | Ordinary protected overrides retain the target-type input contract |
| `IProvideValueTarget.TargetObject` and `TargetProperty` | Ordinary WPF caller assignments/returns compile unchanged |
| `Visual.GetVisualChild`, `Decorator` and `Viewport3D` overrides | The actual override chain preserves WPF's return annotation; inherited framework, panel, grid and text-block paths benefit too |

Annotations are disabled only on the affected declaration headers and restored before method bodies. Nullable warnings remain enabled. Private/internal annotations and analysis remain active. The change preserves CLR signatures, method bodies, initializers, runtime null checks and virtual dispatch.

An oblivious annotation does not promise that a value is non-null or that every null input is valid. Existing runtime rules still apply. For example, RPF still requires a `Freezable` factory to return a fresh mutable instance of the correct runtime type; an invalid factory result still fails its existing checks.

## Verification

Two physically unchanged C# fixtures compile strictly against genuine WPF references. Before the fix, the same source against the preserved RPF baseline reports eight foundation diagnostics and ten additional derived-slot diagnostics. Both compile with zero warnings/errors against the coherent corrected RPF products. No warning suppression, conditional source or caller adaptation is used.

The [C# validation tool](../validation/NullableFoundationContracts/README.md) compares 17 selected public/protected method and accessor rows against the pinned reference metadata, including inherited and most-derived slots. The baseline differs in all 17 rows; the corrected candidate matches all 17. A separate Roslyn check compares 268 method/accessor body and initializer token sequences across the 11 changed source files; all remain identical. That source check is not a claim of byte-identical generated IL.

The [validation package](validation/nullable-foundation/README.md) records exact assembly/source identities and distinguishes the isolated worker baseline from the final integration. The current main-branch comparison preserves all 464 accessible CLR type projections; nullable custom attributes are checked separately. The combined runtime passes 1,795 Linux tests: 1,484 Presentation and 152 WindowsBase retained actor checks, plus 159 freshly compiled Skia rendering checks, with zero failures or skips. Both unchanged source fixtures also compile strictly against these actual products. The current build includes the committed namescope, binding, resource and dispatcher-lifetime changes and AngleSharp 1.8.5.

Genuine reference compilation verifies source contracts; it does not constitute native Microsoft WPF execution or Windows/macOS behavioral certification. This metadata correction introduces no optimization or new performance claim.

## Remaining scope

This is a bounded source-compatibility repair, not complete nullable annotation or WPF API coverage. The broader audit retains additional interface, hook and ordinary caller risks. Missing CLR declarations, hierarchy differences, attributes/defaults and runtime behavior remain separate work. Sealed concrete factory overrides outside this slice retain their annotation inventory debt; no WPF extension point is created by unsealing them.

`IValueConverter`, `RelativeSource` and the new namescope contracts are handled by their own foundation features. RPF-only extensions retain their deliberate nullable annotations. No migration to an RPF-only API is required for the selected canonical WPF contracts.

See the [base-first API worklist](api-parity-worklist.md) and [API extensibility policy](api-extensibility.md).
