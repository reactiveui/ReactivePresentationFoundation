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

### Dispatcher callback failures

Portable `BeginInvoke`, timer, sequencer and synchronization-context `Post` failures now reach dispatcher exception events on the owner thread. `InvokeAsync` keeps callback failures on its public operation task. A filter's `RequestCatch = false` cannot be reversed by later subscribers; handled failures permit queued work to continue. Strict Release builds and all 84 WindowsBase scenarios pass per runtime on Linux across .NET 8–11. See [dispatcher callback failures](../dispatcher-exceptions.md) for handling examples, timer behavior and the missing synchronous Invoke/Windows validation boundaries.

### Solid-color paint resources

Portable Brush/SolidColorBrush now use genuine Animatable/Freezable dependency properties, immutable named/default brushes and weak retained-paint invalidation. Independent copies preserve base/current animation values, and frozen resources support foreign-thread reads. Strict Release builds and all 778 presentation and 131 Skia tests pass per runtime on Linux across .NET 8–11. See [solid-color brushes](../solid-color-brushes.md) for usage and the remaining transform, gradient, image/video brush and conversion gaps.

### Leaf animations

Portable `Animatable`, immutable timeline snapshots and independently scheduled `DoubleAnimation` clocks preserve base assignments while updating effective dependency-property values. Timing/control, composition/removal, coercion, clone/freeze origins, weak lifetime and observable callback failures pass all 17 animation scenarios on Linux across .NET 8–11; the complete presentation suite passes 772 scenarios per runtime. See [leaf animations](../animation-foundation.md) for usage and limits: Storyboard, keyframes, easing, clock trees, UIElement/Visual3D shared animation storage remain pending. [Forward logical MediaClock transport](../media-clock-binding.md) is validated separately; audio-slip coupling and synchronized clock trees remain pending.
