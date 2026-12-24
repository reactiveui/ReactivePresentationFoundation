# RPF.Reactive

[Docs](../README.md) > [API reference](README.md) > RPF.Reactive

`RPF.Reactive` adds `ObserveX()` methods for WPF properties and events. Each one returns an [observable](../reactive/observables-in-five-minutes.md). Read [Reactive programming in RPF](../reactive/README.md) to learn how to use them.

The `ReactiveUI.RPF.Sdk` package adds `RPF.Reactive` to a project that sets `UseWPF` to `true`. It covers the main WPF assemblies. Ribbon and theme types are in [separate packages](../reactive/packages.md).

```csharp
using ReactiveUI.Primitives;
using System.Windows.Controls;

// nameBox is a TextBox and greeting is a TextBlock.
IDisposable subscription = nameBox.ObserveText()
    .Subscribe(text => greeting.Text = $"Hello, {text}");

// Later, when you no longer want updates:
subscription.Dispose();
```

## Find the method for a member

Most of the assembly is [generated extension classes](../reactive/packages.md), made from the WPF types.

| The WPF member | You call | What it returns |
| --- | --- | --- |
| [Dependency property](../fundamentals/dependency-properties.md) `X` | `element.ObserveX()` | `IObservable<T>`, where `T` is the property type |
| [Attached property](../fundamentals/attached-properties.md) `Owner.X` | `Owner.ObserveX(element)` | `IObservable<T>`, where `T` is the type that `Owner.GetX` returns |
| Event `E` | `element.ObserveE()` | `IObservable<TArgs>`, where `TArgs` is the event argument type |
| [Attached event](../reactive/observe-events.md#observe-attached-events) `Owner.E` | `Owner.ObserveE(element)` | `IObservable<TArgs>` |
| [Static event](../reactive/observe-events.md#observe-static-events) `Owner.E` | `Owner.ObserveE()` | `IObservable<TArgs>` |

> [!NOTE]
> **Only dependency properties have property methods.** An ordinary .NET property has no `ObserveX()` method, because nothing reports its changes to RPF.

## Name an extension class

The class name is the type name followed by `Observables`. The class is in the same namespace as the type.

| Type | Extension class | Namespace |
| --- | --- | --- |
| `TextBox` | `TextBoxObservables` | `System.Windows.Controls` |
| `ButtonBase` | `ButtonBaseObservables` | `System.Windows.Controls.Primitives` |
| `PageFunction<T>` | `PageFunctionObservables` | `System.Windows.Navigation` |

You do not write the class name in your code. Add the `using` line for the namespace, and the methods appear on the type.

Each class covers only the members that its type declares. A `Button` also has the methods of `ButtonBase`, `ContentControl`, `Control` and every other base type. To find a method, look up the type first, then its base types.

> [!WARNING]
> **Watch out: a missing `using` line.** `button.ObserveIsPressed()` comes from `ButtonBaseObservables`, in the namespace of `ButtonBase`. Add `using System.Windows.Controls.Primitives;`, not only `using System.Windows.Controls;`.

## Read the generated tables

The five pages under [Generated extension classes](#generated-extension-classes) use the same layout.

- Each extension class adds observables for one type, named in the "Extends" column.
- A row lists only the members that its type declares. You also get the members of its base types.
- A name with no label is called on an object, such as `nameBox.ObserveText()`.
- A name after "Attached:" is called on the type, and you pass an object, such as `Grid.ObserveRow(button)`.
- A name after "Static:" is called on the type, and you pass nothing.

In the examples on those pages, `_subscriptions` is a group that disposes subscriptions together. See [Subscriptions and lifetime](../reactive/subscriptions-and-lifetime.md#group-subscriptions).

## Know what values you receive

| Observable for | Return type | When you subscribe | After that |
| --- | --- | --- | --- |
| A property | `IObservable<T>` | You get the [current value](../reactive/observe-properties.md#know-which-values-arrive), before `Subscribe` returns. | You get each change. |
| An event | `IObservable<TArgs>` | You get nothing. | You get a value each time the event happens. |

- Property values arrive on the thread that changes the property. That is the thread that owns the object.
- Event values arrive on the thread that raises the event, inside the event.
- Neither stream calls `OnCompleted` or `OnError` on its own.
- An event sends its arguments. It does not send the `sender` object.
- An event with no arguments sends [`RxVoid`](../reactive/observe-events.md#read-the-naming-rules).
- A handler with more than two parameters, or with `ref` parameters, sends a tuple. See [Observe events](../reactive/observe-events.md#watch-events-with-unusual-handlers).
- A routed event that an earlier handler marked as handled sends nothing.

A value can be `null` when the WPF property allows it. The `WindowsWpf` backend does not mark these types with `?`, so the compiler does not warn you.

If a property already uses the name `ObserveX`, the event method is called `ObserveXEvent()`. Methods for obsolete WPF members are obsolete too, so the compiler warns you.

## Subscribe and dispose safely

`Subscribe` returns an `IDisposable`. Dispose it when the window or control that owns it is finished.

| Subscription | What `Dispose` does |
| --- | --- |
| Property | Stops the values. `Portable` removes the subscriber. `WindowsWpf` clears the binding behind it. |
| Event | Stops the values at once, then removes the handler. |

- Call the method and subscribe on the [UI thread](../fundamentals/threading.md).
- Dispose property subscriptions on that thread too. On the `WindowsWpf` backend, another thread throws `InvalidOperationException`.
- You can dispose an event subscription from another thread. RPF then removes the handler later, on the owner's thread.
- Dispose subscriptions to static events. They otherwise live as long as the app.

> [!WARNING]
> **Watch out: frozen objects.** On the portable backend, observing a property of a [frozen](../fundamentals/dependency-properties.md#freeze-an-object) object, such as `Brushes.Red`, throws `InvalidOperationException`. Read the property instead.

The "Go deeper" sections of [Observe properties](../reactive/observe-properties.md#go-deeper) and [Observe events](../reactive/observe-events.md#go-deeper) list every edge case.

## RPF.Reactive namespace

These two classes are written by hand. Add `using RPF.Reactive;` to use them.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `DependencyObjectExtensions` | static class | Observes any dependency property that you name by its identifier, including your own. | `ObserveValue(DependencyProperty property)` returns `IObservable<object?>`. It extends `DependencyObject`. |
| `DispatcherExtensions` | static class | Makes a [sequencer](../reactive/scheduling.md) that runs work on a dispatcher's thread. | `ToRpfSequencer()` and `ToRpfSequencer(DispatcherPriority priority)` return `ISequencer`. They extend `Dispatcher`. |

`ToRpfSequencer()` uses `Normal` priority. See [Scheduling](../reactive/scheduling.md).

Use a generated method when one exists, because it gives you the right type. `ObserveValue` gives you `object?`, so you have to cast.

```csharp
using ReactiveUI.Primitives;
using RPF.Reactive;
using System.Windows.Controls;

// nameBox is a TextBox and status is a TextBlock.
IDisposable subscription = nameBox.ObserveValue(TextBox.TextProperty)
    .Map(static value => (string)value!)
    .Subscribe(text => status.Text = text);
```

## Generated extension classes

Choose the page by the namespace of the type you have.

| Page | Namespaces |
| --- | --- |
| [Controls](rpf-reactive-controls.md) | `System.Windows.Controls`, `System.Windows.Controls.Primitives` |
| [Animation](rpf-reactive-animation.md) | `System.Windows.Media.Animation` |
| [Media](rpf-reactive-media.md) | `System.Windows.Media`, `.Effects`, `.Imaging`, `.Media3D` |
| [Windows, elements and input](rpf-reactive-windows-and-input.md) | `System.Windows`, `.Input`, `.Input.Manipulations`, `.Ink`, `.Interop`, `.Threading` |
| [Documents, data and other](rpf-reactive-documents-and-data.md) | `System.Windows.Documents`, `.Documents.Serialization`, `.Data`, `.Shapes`, `.Navigation`, `.Shell`, `.Annotations`, `.Annotations.Storage`, `.Automation`, `.Diagnostics`, `.Markup`, `.Markup.Localizer`, `System.Windows.Xps.Serialization`, `System.Xaml`, `System.ComponentModel`, `System.Diagnostics`, `System.IO.Packaging`, `System.Printing`, `Microsoft.Win32` |

## See also

- [Observe properties](../reactive/observe-properties.md)
- [Observe events](../reactive/observe-events.md)
- [Reactive packages](../reactive/packages.md)
- [Portable-only API](../reactive/portable-only-api.md)
