# Reactive properties, events, scheduling and animation

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/rpf-logo-dark.png">
  <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/rpf-logo-light.png">
  <img alt="RPF logo" src="../../assets/branding/rpf-logo-light.png" width="160">
</picture>

[Home](../../README.md) · [Guide index](README.md) · [API and examples](api-and-examples.md)

Test counts and .NET 8–11 matrices below belong to the linked historical receipts. Current runtime targets are .NET 10 and 11; those receipts do not establish current-source suite totals or complete platform acceptance.

## Reactive properties, events and scheduling

`RPF.Core` supplies `ReactiveProperty<T>` and `ReactivePropertyStore` as a composition primitive. Properties have a name, default value and optional validator. The store provides `GetValue`, `SetValue`, `ClearValue`, `HasLocalValue`, `ObserveValue` and `ObserveChanges`:

Declare shared imports in the project so future namespace changes stay in one place:

```xml
<ItemGroup>
  <Using Include="RPF.Core" />
  <Using Include="RPF.Reactive" />
  <Using Include="System.Windows.Controls" />
  <Using Include="System.Windows.Threading" />
</ItemGroup>
```

```csharp
var width = new ReactiveProperty<float>("Width", 80,
    static value => value >= 0 && float.IsFinite(value));
var properties = new ReactivePropertyStore();
properties.SetValue(width, 220);
float currentWidth = properties.GetValue(width);
IObservable<float> values = properties.ObserveValue(width);
```

`ObserveValue` emits the current value and subsequent changes; `ObserveChanges` emits future old/new changes without replay. Equal effective values do not notify. Access and subscription require the creating thread. Dispose subscriptions to detach them. This storage primitive does not itself implement WPF binding, metadata, inheritance or dependency-property precedence.

Portable `System.Windows.Freezable` supports deep copies, descendant change notifications and immutable resources that can be read across threads. Frozen instances release their creating dispatcher and reject writes; editable copies acquire the caller's dispatcher. Freeze retires reactive observer captures without completing observers or disposing caller-owned handles. All 755 presentation, 76 WindowsBase and 27 Core tests pass per runtime on Linux across .NET 8–11. See the [Freezable guide](../freezable.md) for copying, shared defaults and the current cycle/expression limits. Assigned collection values now copy and freeze without materializing an unused fallback; ten new graph cases and all 94 WindowsBase scenarios pass per runtime across .NET 8–11.

`RPF.Reactive` gives the two UI backends common adapters:

```csharp
using System.Windows.Controls;
using System.Windows.Threading;

IObservable<object?> textValues = editor.ObserveValue(TextBox.TextProperty);
var uiSequencer = editor.Dispatcher.ToRpfSequencer(DispatcherPriority.Normal);
```

Here `editor` is a TextBox created on the UI thread. Native WPF observation uses a dispatcher-owned binding observer; create, subscribe and dispose that observer on its owning dispatcher. Portable DependencyObject also exposes `ObserveChanges`, and portable UIElement exposes `ObserveEvent(RoutedEvent)`; these extra instance APIs are not native WPF APIs. Use `ObserveValue` and `ToRpfSequencer` for shared source across backends.

The sequencer returns ReactiveUI.Primitives `ISequencer` for immediate or deadline-based `IWorkItem` scheduling, dispatcher priority and cancellation-aware work. Deadlines use a monotonic timestamp rather than wall-clock delay arithmetic. Schedule UI updates through the owning dispatcher instead of accessing controls from worker threads. See [dispatcher adapters](../../src/RPF.Reactive/DispatcherExtensions.cs) and [native sequencer](../../src/RPF.Reactive/NativeDispatcherSequencer.cs). Optional [portable dispatcher lifetime scopes](../dispatcher-lifetime.md) keep synchronous callbacks alive by rejecting shutdown until their owner-thread scope is released.

### Typed observables for every property and event

`RPF.Reactive` generates a typed `IObservable<T>` for every public dependency property and event of the WPF assemblies (WindowsBase, PresentationCore, PresentationFramework, System.Xaml, ReachFramework, System.Printing and System.Windows.Input.Manipulations), on both the portable and the native WPF backend. A Roslyn source generator writes them at build time as C# 14 extension members built on ReactiveUI.Primitives, with no reflection, so they are safe for trimming and Native AOT. They are additive RPF API: WPF has no equivalent.

The members sit in the namespace of the type they observe, so the usual `using System.Windows.Controls;` brings them in:

```csharp
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

IObservable<double> opacity = border.ObserveOpacity();            // dependency property: current value, then each change
IObservable<int> row = Grid.ObserveRow(button);                    // attached property, through its owner
IObservable<RoutedEventArgs> checks = toggle.ObserveChecked();     // routed event with a CLR accessor
IObservable<DependencyPropertyChangedEventArgs> contexts = element.ObserveDataContextChanged();
IObservable<MouseButtonEventArgs> presses = Mouse.ObserveMouseDown(element); // attached event, through its owner
IObservable<EventArgs> idle = ComponentDispatcher.ObserveThreadIdle();      // static event
```

- A dependency property `X` gives `ObserveX()`, typed as the property. It emits the current effective value, then each change, like `ObserveValue`.
- An attached property gives a static `Owner.ObserveX(element)`, typed by the property's `GetX` method.
- An event `E` gives `ObserveE()`, typed as the handler's argument. A handler without parameters gives `RxVoid`. When a property observable already has the plain name, the event observable is `ObserveEEvent()`.
- An attached event with `AddEHandler` and `RemoveEHandler` gives a static `Owner.ObserveE(element)`. A static event gives a static `Owner.ObserveE()`.
- Members of generic types, such as `PageFunction<T>.Return`, are generic extension members.
- An event of an interface gives an extension member on the interface, such as `inputElement.ObserveKeyDown()` on `IInputElement` and `view.ObserveCurrentChanged()` on `ICollectionView`.
- A handler that takes arguments by reference, returns a value or has more than two parameters gives an observable of a tuple of its argument values, named after the parameters: `ComponentDispatcher.ObserveThreadFilterMessage()` is an `IObservable<(MSG Msg, bool Handled)>` and `host.ObserveMessageHook()` an `IObservable<(nint Hwnd, int Msg, nint WParam, nint LParam, bool Handled)>`. The values are those on entry to the handler. The observing handler leaves `ref` arguments unchanged and returns the default value, so observing never handles a message; add a handler to handle one.
- Each subscription adds one handler, and disposing it removes the handler. Disposal from another thread stops delivery at once and removes the handler on the thread that owns the source. For a static event, such as `ComponentDispatcher.ThreadIdle`, that is the thread that subscribed. A disposed subscription holds neither the source nor the observer.
- Obsolete WPF members give obsolete observables. A member is skipped when the type already has a member of the same name, such as `ButtonBase.ObserveClick()`.
- The ribbon (`System.Windows.Controls.Ribbon`) has its observables in the companion package `RPF.Reactive.Ribbon`, such as `ribbon.ObserveShowQuickAccessToolBarOnTop()`, so that applications without a ribbon do not take a dependency on it. A project can choose the observed assemblies with the MSBuild property `RPFObservedAssemblies` (made visible with `<CompilerVisibleProperty Include="RPFObservedAssemblies" />`).
- The theme assemblies declare the same type names in `Microsoft.Windows.Themes`, so each has its own companion package: `RPF.Reactive.Themes.Aero`, `RPF.Reactive.Themes.Aero2`, `RPF.Reactive.Themes.AeroLite`, `RPF.Reactive.Themes.Classic`, `RPF.Reactive.Themes.Luna` and `RPF.Reactive.Themes.Royale`, such as `decorator.ObserveBorderStyle()` on `ClassicBorderDecorator`. Reference only the one for the theme assembly the application references.

A handler with `out` parameters, pointers, by-reference returns or by-reference-like parameter types would have no observable; no public WPF event has one. RPF-only types in `RPF.*` namespaces are not covered. The test `GeneratedObservableCoverageTests` fails if any other public property or event lacks an observable.

### Dispatcher callback failures

Portable `BeginInvoke`, timer, sequencer and synchronization-context `Post` failures now reach dispatcher exception events on the owner thread. `InvokeAsync` keeps callback failures on its public operation task. A filter's `RequestCatch = false` cannot be reversed by later subscribers; handled failures permit queued work to continue. Strict Release builds and all 84 WindowsBase scenarios pass per runtime on Linux across .NET 8–11. See [dispatcher callback failures](../dispatcher-exceptions.md) for handling examples, timer behavior and the missing synchronous Invoke/Windows validation boundaries.

### Solid-color paint resources

Portable Brush/SolidColorBrush now use genuine Animatable/Freezable dependency properties, immutable named/default brushes and weak retained-paint invalidation. Independent copies preserve base/current animation values, and frozen resources support foreign-thread reads. Strict Release builds and all 778 presentation and 131 Skia tests pass per runtime on Linux across .NET 8–11. See [solid-color brushes](../solid-color-brushes.md) for usage and the remaining transform, gradient, image/video brush and conversion gaps.

### Leaf animations

Portable `Animatable`, immutable timeline snapshots and independently scheduled `DoubleAnimation` clocks preserve base assignments while updating effective dependency-property values. Timing/control, composition/removal, coercion, clone/freeze origins, weak lifetime and observable callback failures pass all 17 animation scenarios on Linux across .NET 8–11; the complete presentation suite passes 772 scenarios per runtime. See [leaf animations](../animation-foundation.md) for usage and limits: Storyboard, keyframes, easing, clock trees, UIElement/Visual3D shared animation storage remain pending. [Forward logical MediaClock transport](../media-clock-binding.md) is validated separately; audio-slip coupling and synchronized clock trees remain pending.

Verified on Linux. Not verified on Windows or macOS.
