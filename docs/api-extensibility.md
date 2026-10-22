# WPF API extensibility

RPF's compatibility target includes the ways an application or control library can extend WPF. A matching class name and public members are insufficient if a derived control cannot compile, load or receive its overrides.

Use the C# [extensibility audit](../tools/WpfExtensibilityAudit/README.md) to compare built assemblies and run its regression gate. The [validation record](validation/api-extensibility/README.md) separates declaration, source/binary, allocation and sample evidence.

For APIs shared with WPF, preserve the declared base class, implemented interfaces, class visibility, abstract and sealed modifiers, accessible constructors, and public and protected member signatures. Preserve virtual slots, override accessibility and sealed overrides. An override must participate in the real operation that owns the callback; adding an unused protected method does not provide compatibility.

Public WPF classes that allow derivation must also allow derivation in RPF. Classes that WPF seals should retain that restriction. Static classes, value types, delegates and internal implementation helpers must not be indiscriminately unsealed. An RPF extension should respect the original class's construction, ownership and override contracts while adding its functionality.

Changes need both declaration and behavioral checks:

1. Compare the built RPF assemblies with a pinned Microsoft WPF reference pack using public and protected declaration metadata. Record the actual declaring assembly and forwarding identities, and distinguish compiler-generated interface implementation flags from overridable members.
2. Compile derived callers against the genuine WPF reference assemblies. Where portable loading supports the dependency set, run the unchanged caller against RPF. Also build the same source through the portable SDK to check source compatibility.
3. Exercise the override through its normal producer: resource lookup, layout, property publication or another actual operation. Check reentry, ownership and lifetime where that operation permits application callbacks.
4. Retain the baseline failure and add a regression check. Measure the affected hot path when a new virtual call or storage change could affect allocation or execution cost.

Reference assembly analysis establishes declaration compatibility. Compiling WPF pages on Linux does not establish native Windows behavior. Windows and macOS execution require later validation on those operating systems.

## Corrected sealing restrictions

The built-assembly audit compares 14 RPF assemblies with 50 assemblies from the pinned Microsoft Windows Desktop 10.0.13 reference pack. Its intersection contains 254 accessible classes. It identified these 20 classes as sealed in RPF and unsealed in WPF:

| Declaring RPF assembly | Classes |
| --- | --- |
| PresentationCore | `System.Windows.Input.KeyEventArgs`, `MouseWheelEventArgs`, `TextCompositionEventArgs`; `System.Windows.Media.DrawingContext`, `DrawingVisual`, `FontFamily`, `FormattedText`, `Typeface` |
| PresentationFramework | `System.Windows.ResourceDictionary`, `DataTemplate`, `DataTrigger`, `Trigger`; `System.Windows.Controls.ControlTemplate`, `Image`, `TextChangedEventArgs`; `System.Windows.Data.RelativeSource`; `System.Windows.Documents.BlockCollection`, `InlineCollection`, `TextPointer` |
| RPF.WindowsBase | `System.Windows.Threading.DispatcherOperation`, forwarded by the portable WindowsBase facade |

These restrictions are removed without adding instance fields or changing constructors or base classes. The associated merged-resource cycle detector uses reference identity at every depth, including its overflow set. Distinct derived dictionaries may override equality without becoming false cycles; genuine reference cycles still fail.

Two existing implementations also needed changes to support derivation safely. The later [DrawingContext facade migration](drawing-context-facade.md) restores its abstract `DisposeCore` contract and moves the RPF protected virtual `Dispose(bool)` extension to `RPF.Presentation.DrawingRecorder`. Recorder disposal retains its once-only recording completion and suppresses finalization after successful cleanup.

`FontFamily` now uses WPF's overridable `Equals(object)` contract. Its RPF-only `IEquatable<FontFamily>` interface and `Equals(FontFamily)` overload are removed. The extra overload changed ordinary WPF source's overload resolution, bypassing derived object equality; forwarding it to virtual equality would also recurse through the common `base.Equals(otherFamily)` override pattern. Code using that additional interface must use object equality instead. Source calls such as `family.Equals(otherFamily)` continue compiling and now bind to the canonical virtual method. Previously compiled RPF-only callers referencing the removed typed signature must be rebuilt. Ordinary family-name equality remains case-insensitive.

Unsealed does not mean publicly constructible. WPF exposes no public or protected constructor for `DrawingContext`, `BlockCollection`, `InlineCollection`, `TextPointer` or `DispatcherOperation`. Their declaration flags must still match, but this repair does not invent constructors to permit otherwise unsupported external subclasses.

The shared [ShiftThemeDictionary](../samples/OperationsDashboard/OperationsDashboard.Controls/ShiftThemeDictionary.xaml) demonstrates an ordinary `x:Class` dictionary used by the sample and dashboard. Its code-behind derives from `ResourceDictionary`, calls generated `InitializeComponent`, and updates real keyed brushes consumed through `DynamicResource`. Applications can use this pattern without an RPF-specific base class.

Local validation passes 2,169 current managed tests with zero failures/skips, an unchanged earlier SDK actor's 384 tests, genuine-reference derived callers, seventeen allocation/lifetime observations and the sample/dashboard raster and native lifecycle checks. The measured allocation paths have no regression. See the [validation record](validation/api-extensibility/README.md) for exact actors, scopes and remaining failures outside this repair.

## Canonical property-method restrictions

`DependencyObject.GetValue`, ordinary `SetValue`/`ClearValue`, and `SetCurrentValue` now match WPF's nonvirtual public methods. The existing authorized-key overloads retain their direct validation and mutation paths. All six property/key overloads are checked through eight base and derived static type families. This corrects an earlier RPF extension conflict; ordinary WPF subclasses already obey these restrictions and need no source changes.

RPF's framework specializations and optional custom extensions use protected virtual `GetValueCore`, `SetValueCore`, `ClearValueCore` and `SetCurrentValueCore` hooks. Explicit `base.*Core` calls preserve direct-base behavior. Earlier RPF-only public overrides must move to the corresponding protected hook and be rebuilt; existing binaries containing those overrides cannot use the corrected base slots. See [the migration and validation guide](dependency-object-call-extensibility.md). The composed Linux gate passes 2,030 tests, with unchanged instance fields and matched allocation amounts. This slice does not complete the property system or native Windows/macOS verification.

## Remaining compatibility work

The audit also records constructor, hierarchy, abstract-class, interface and member-contract differences. Those findings are retained rather than hidden by a sealing-only check. In particular:

- `DrawingContext` now has its canonical abstract hierarchy and implemented drawing slots; additional drawing operations remain outstanding. Its portable recording API is available through `RPF.Presentation.DrawingRecorder`.
- `DataTemplate` and `ControlTemplate` still need `FrameworkTemplate` ancestry and its operational contracts.
- `RelativeSource` still needs its canonical markup base, constructors and additional behavior.
- Input and text-change event arguments still have constructor and base-type gaps.
- Canonical protected hooks need real dispatch. Examples include `ResourceDictionary.OnGettingValue` and Image's measure override path.
- Other abstract-class and utility-class declaration differences remain in the detailed report.

The reusable audit distinguishes a missing declaration from a member available through a resolved base, and records unresolved external or generic bases separately. Interface implementation methods with metadata `virtual final` flags are not ordinary override points. The regression gate rejects newly restrictive sealing even when a baseline contains that debt, changed known discrepancies, lost matched types, and a changed reference input set. It does not certify complete API or behavioral parity.

The desktop compatibility inventory continues to track broader missing APIs and behavior. An extensibility fix does not imply that the containing control or feature has complete WPF parity.
