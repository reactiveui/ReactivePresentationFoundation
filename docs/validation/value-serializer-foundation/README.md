# ValueSerializer foundation validation

This feature adds the twelve declared public/protected `ValueSerializer` members and two `IValueSerializerContext` members in their canonical `System.Xaml` owner. It implements the five extensible virtual methods, protected error helpers, context and metadata discovery, declared two-direction converter adaptation, and the scoped string policy. The BCL continues to own `ValueSerializerAttribute`.

This is the base feature, not complete named-serializer or factory parity. Intrinsic numeric/bool/enum/URI factory selection without an actual converter attribute is explicitly native-unverified. Date/time and the other public named serializers, XAML schema/read/write/compiler consumers, and native Windows observations remain separate work. No browser implementation or Certum tooling is changed.

## Provenance and contract

Only pinned public Microsoft reference declarations/XML and the public documentation quoted in [POLICY.md](provenance/POLICY.md) informed this cleanroom implementation. The reference pack is `Microsoft.WindowsDesktop.App.Ref 10.0.13`; no WPF implementation/source bodies were inspected or executed. The class remains abstract/nonsealed, its five conversion/reference methods remain virtual/nonfinal, its protected helpers remain nonvirtual, and every canonical reference position retains WPF's nullable-oblivious contract and exact parameter name.

The final declaration comparator compares **all recorded properties with no exclusions**, including return/argument flags, defaults, custom attributes, and effective nullable positions. Both images report derived `HasDefaultValue=true` on all thirteen return parameters. An early progress report incorrectly inferred a difference and an initial checker unnecessarily excluded that property; the correction and historical checker are retained. Raw PE inspection independently records no return `Param` row on any of the fourteen method headers, no argument constants/custom attributes, and no custom attributes on the two types. The required-abstract analyzer suppression is not emitted.

## Operational checks

The unchanged genuine revision005/006 binaries first reach a healthy real private-framework control and then fail on the actual absent serializer types. After implementation all thirteen entries succeed unchanged, including type/string attribute resolution, property/type/context precedence, constructor errors, explicit-null suppression, unsupported base/helper behavior, and string/null identity. The actual RPF SDK compiles the same six physical sources with zero warnings/errors and its twelve entries run through the same actual framework owner graph. Every loaded family DLL is checked against the selected final product hashes.

Fourteen permanent tests add provider mutation/removal/reentry/failure, original context/constructor errors, converter direction and invariant-context behavior, no conversion during discovery, exact string handling, nullable inputs, and two distinct physical threads. Worker setup/join is bounded and threads are background workers. The two C# `dotnet run` examples roundtrip `12.5` and `ref:7`; their ordinary source also compiles strictly against the genuine public WPF API.

Collectible-context tests exercise real plugin serializers and converter adapters, string-form type resolution and unresolved names. Held instances provide a positive root control; after release the serializer and adapter instances collect while the worker is still alive. A separate plugin's PE reference table proves it has **zero RPF/System.Xaml references**. Its plain/reflection controls collect, while its `TypeDescriptor.GetAttributes`/`GetConverter` and refresh paths observe type/ALC weak references still alive after twelve forced GC cycles. This reproduces retention in the BCL path; it does not prove a permanent leak or an exact internal root. Plugin unloading remains unverified. Provider support is preserved instead of silently bypassed with reflection.

## Epochs and interrupted staging

The original planning/reference fixtures remain frozen at their original source epoch. The initial source-matched implementation baseline was published `5667a88e`, followed by published markup `f71c0be1`. That complete Linux gate passed 2,044 tests (344 WindowsBase, 1,541 Presentation, 159 Skia). Published notification parameter epoch `1e3bd107` was separately pulled and replayed with a fresh WindowsBase actor and the same 2,044 passing tests plus 25 successful genuine/SDK entries.

Main then added the System.Xaml generator/legacy markup-attribute refactor and application/window dialog contracts in `7776bdfa`. The final closure is rebuilt against these inputs and preserves those changes. The initial current-main compile using a historical parameter-name-only PC reference is retained as qualified history; the authoritative current compile uses the guarded current PC/WB references. A later docs-only pull does not alter product source.

ENOSPC interrupted the first notification-epoch runtime staging. Original empty exit files remain unknown, never pass. Only newly unlinked runtime aliases were partial; frozen sources/products were verified intact. Storage recovery and repaired independent aliases preceded fresh successful `run002` receipts. No original frozen dependency was edited through a hardlink.

## Performance scope

Allocation observations use the same physical thread and a positive allocation control, with first-operation bytes/ticks and warmed 4,096-operation batches recorded separately. Ordinary dependency-object construction remains 120 B and warmed `GetValue` remains 0 B on the tested Linux x64/.NET 10 runtime. Warm string/context discovery, base capability/type references, and the example's cached-small-integer formatting allocate 0 B; new attributed serializers, converter adapters, and parsed value records allocate 24 B. These are scoped managed observations, not a speedup claim or comparison with native WPF.

An initial generic observation host omitted contextual reflection and returned null for the converter case; its apparent 0 B result is invalid adapter evidence and remains historical. The corrected private observer enters contextual reflection and the measured factory rejects null. Final successful converter-adapter discovery measures a real fresh adapter. No global RPF discovery cache, target map, pooling, ordinary-DO field, or property hot-path modification is introduced.

Final receipts, source/product/actor manifests, and exact current test totals are in `records`. Windows native behavior and macOS have not been run locally. The parent integration independently rebuilds/replays the composed current tree before the unsigned commit and README/worklist update.

## Final current-main result

The authoritative source epoch is `a6c14344282e5275b739cd2210318fc3d81e4b00`, whose product sources are identical to `7776bdfa`. The System.Xaml compile includes both the published generated markup attribute and these four new files. The forced PresentationFramework compile uses current guarded implementation/reference inputs; its actual Csc invocation is retained. Fresh bounded-thread WindowsBase and current dialog-inclusive Presentation actors pass **344 + 1,564** tests; the retained Skia actor passes **159**, for **2,067 passed, zero failed/skipped**. Fourteen WindowsBase rows are new in this feature.

The aggregate has 437 passing checks; the unchanged genuine before/after comparison adds 132 passing checks, exact declaration comparison adds six, and the seven BCL lifetime pairs add 49. These are checks of overlapping contracts, not extra test-row totals. All 25 genuine/SDK entries return 31. Actual fixture PE assembly references explain why genuine binaries load the WindowsBase forwarding facade while the SDK binds directly to RPF.WindowsBase and loads five implementation families. Every required owner is private and byte-identical to the selected products; an unused facade is not forcibly loaded. The first aggregate's incorrect universal-facade assumption is preserved as a checker failure, not a product failure. Another historical comparison matched output directory labels instead of entry identity; the final comparison uses unchanged binary/type/method identity.

The final packet preserves the original reference metadata, first missing-type failures, incorrect initial metadata interpretation/checker, invalid null-adapter measurement, storage interruption, and intermediate compile/reference qualifications. Final `records` separate these historical diagnostics from authoritative current receipts. Bounded-worker source corrections are harness changes; the four product source hashes remain unchanged.

## Next serializer branches

The pinned public-reference inventory contains 32 public direct ValueSerializer subclasses. Its next small branch is the public `System.Windows.Markup.DateTimeValueSerializer` in System.Xaml, after a separate exact API/date-format/kind policy audit. The four reference families expose no `System.Windows.Markup.StringValueSerializer` or `TimeSpanValueSerializer` type definition; this feature's string implementation is private and does not fabricate either public class.

Subsequent groups should proceed by operational dependencies: the seven individual 3D values whose existing converters can be audited for real reuse; WindowsBase 2D values after their canonical converter/parser gaps close; then input gestures/keys and the resource-aware media/geometry/transform and collection groups. Public named serializer classes remain API work even if a private factory adapter can convert the value. No complete factory result-type or intrinsic numeric-selection compatibility is claimed by this base slice.
