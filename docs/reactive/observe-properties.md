# Observe properties

[Docs](../README.md) > [Reactive](README.md) > Observe properties

**In one line:** Call `ObserveX()` to get a property's current value and every later change.

RPF gives each public [dependency property](../fundamentals/dependency-properties.md) an `ObserveX()` method that returns an [observable](observables-in-five-minutes.md). `Text`, `Width` and `IsChecked` are examples.

## Observe one property

Add `Observe` to the front of the property name.

```csharp
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

IObservable<double> opacity = border.ObserveOpacity();
IObservable<bool?> isChecked = checkBox.ObserveIsChecked();
IObservable<object?> selected = listBox.ObserveSelectedItem();
```

The value type matches the property type. `ObserveOpacity()` gives `double`, so you do not need to cast.

Each method is in the namespace of the type that declares the property, not always the type you use:

| Property | Declared on | Namespace to add |
| --- | --- | --- |
| `Opacity` | `UIElement` | `System.Windows` |
| `Text` of a `TextBox` | `TextBox` | `System.Windows.Controls` |
| `IsChecked` | `ToggleButton` | `System.Windows.Controls.Primitives` |
| `SelectedItem` of a `ListBox` | `Selector` | `System.Windows.Controls.Primitives` |

> [!WARNING]
> **Watch out: a missing method is often a missing `using`.** If the compiler cannot find a method, check the `using` lines.

## Know which values arrive

| When | What you receive |
| --- | --- |
| You subscribe | The current value, at once. |
| The value changes | The new value. |
| The value is set to what it already was | Nothing. |
| You dispose the subscription | Nothing more. |

> [!NOTE]
> **The current value comes first.** Your screen starts correct without extra code.

![A time line for ObserveText(). At Subscribe it sends the current value, Hi. It then sends each change, Hi! and Hi!!. Nothing is sent after Dispose.](../images/reactive/observe-text-values.jpg)

```csharp
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using System.Windows.Controls.Primitives;

checkBox.ObserveIsChecked()
    .Subscribe(value => saveButton.IsEnabled = value == true)
    .DisposeWith(_subscriptions);
```

> [!IMPORTANT]
> **Limit: `DisposeWith` throws on the `Portable` backend.** Use `Add` there instead, as [Subscriptions and lifetime](subscriptions-and-lifetime.md) shows.

Here `_subscriptions` is a group that disposes them together. See [Subscriptions and lifetime](subscriptions-and-lifetime.md).

You receive the effective value. The effective value is the value the property has now, whether your code, XAML, a binding or a style set it.

## Skip the first value

Sometimes you only care about changes. `Skip(1)` drops the current value.

```csharp
nameBox.ObserveText()
    .Skip(1)
    .Subscribe(_ => unsavedLabel.Text = "You have unsaved changes")
    .DisposeWith(_subscriptions);
```

## Observe an attached property

For an [attached property](../fundamentals/attached-properties.md), call the method on the type that defines the property, and pass the object. For `Grid.Row`, that type is `Grid`.

```csharp
using System.Windows.Controls;

IObservable<int> row = Grid.ObserveRow(button);
IObservable<int> span = Grid.ObserveRowSpan(button);
```

## Observe a property by its identifier

Each dependency property has a static identifier, such as `TextBox.TextProperty`. `ObserveValue` accepts that identifier.

```csharp
using RPF.Reactive;
using System.Windows.Controls;

IObservable<object?> text = nameBox.ObserveValue(TextBox.TextProperty);
```

The values are `object?`, so you have to cast them. Use this method when:

- your code only knows the property while it runs, or
- the property belongs to your own control, or to a library that has no generated methods.

```csharp
using ReactiveUI.Primitives;
using RPF.Reactive;

// Gauge is your own control with a "Level" dependency property of type double.
gauge.ObserveValue(Gauge.LevelProperty)
    .Map(static value => (double)value!)
    .Subscribe(level => levelText.Text = $"{level:0}%")
    .DisposeWith(_subscriptions);
```

## Read the generated names

| Member | Method | Value type |
| --- | --- | --- |
| Property `X` | `element.ObserveX()` | The property type |
| Attached property `Owner.X` | `Owner.ObserveX(element)` | The type `Owner.GetX` returns |
| Any dependency property | `element.ObserveValue(Owner.XProperty)` | `object?` |

If an event already uses a name, the property keeps `ObserveX()`. The event becomes `ObserveXEvent()`. See [Observe events](observe-events.md).

## Observe or bind?

Use a [binding](../data/data-binding.md) in XAML when you only need to show a value. Use an observable when you need to run code, filter values or combine several of them.

## Where the methods come from

RPF runs a [source generator](packages.md) while it builds its own packages, so your project gets ready-made methods. The methods use no [reflection](../platform/native-aot-and-trimming.md).

## Go deeper

### How it works

The generated method is one line. This is a simplified copy for `TextBox.Text`:

```csharp
public static partial class TextBoxObservables
{
    extension(TextBox source)
    {
        public IObservable<string> ObserveText() =>
            ObservableProperties.Observe<string>(source, TextBox.TextProperty);
    }
}
```

`ObservableProperties` is an internal helper of `RPF.Reactive`, so your own code cannot call it. `ObservableProperties.Observe<T>` wraps `ObserveValue` and casts each `object?` value to `T`. Nothing attaches until you call `Subscribe`. Each `Subscribe` call attaches on its own.

| Step | `Portable` | `WindowsWpf` |
| --- | --- | --- |
| Attach | Adds a subscriber to the object's `ReactivePropertyStore`. | Creates a private `DependencyObject` and a one-way `Binding` to your property. |
| First value | Sent inside `Subscribe`, after the subscriber is added. | Sent inside `Subscribe`, after the binding is set. |
| Later values | Sent synchronously by the code that changes the property. | Sent by the property changed callback of the private object. |
| `Dispose` | Removes the subscriber. | Clears the binding. |

On `Portable`, value types and strings are compared with `Equals`. Other reference types are compared by reference. So a new but equal object still sends a value.

The stream never calls `OnCompleted` or `OnError` on its own.

### Every option

The types behind these methods are [`DependencyObjectExtensions`](../reference/rpf-reactive.md#rpfreactive-namespace) and the [generated extension classes](../reference/rpf-reactive.md#generated-extension-classes).

The generator picks the shape of the method from the members of the type.

| The type has | You get |
| --- | --- |
| `XProperty` and a public property `X` on a `DependencyObject` | `element.ObserveX()`, typed as the property |
| `XProperty` and a public static `GetX(element)` | `Owner.ObserveX(element)`, typed as `GetX` returns |
| `XProperty` alone on a `DependencyObject` | `element.ObserveX()`, typed `object` |
| `XProperty` alone on another type | `Owner.ObserveX(element)`, typed `object` |

A method is left out when the type already has an instance member with that name. A member marked obsolete as an error gets no method.

### Exceptions and edge cases

| Case | Result |
| --- | --- |
| The source or the property identifier is `null` | `ArgumentNullException` |
| `Portable`: `ObserveX()` or `Subscribe` on another thread | `InvalidOperationException` |
| `WindowsWpf`: `Subscribe` on another thread | `InvalidOperationException` |
| `Portable`: the object is a frozen `Freezable`, such as `Brushes.Red` | `ObserveX()` throws `InvalidOperationException` |
| `Portable`: the object is frozen after you subscribe | The subscription is dropped. No completion is sent. |
| Your code throws on the first value | `Subscribe` throws, and nothing stays attached. |

> [!WARNING]
> **Watch out: setting the property inside its own subscriber.** On `Portable`, later subscribers get the new value first and then the old one.

> [!WARNING]
> **Watch out: a subscriber that throws.** On `Portable`, the exception reaches the code that set the property. The value is already stored, and later subscribers miss it.

### Performance

- Each `ObserveX()` call creates a few small wrapper objects. Store the result if you subscribe to it often.
- Each `Subscribe` creates its own observers. On `WindowsWpf` it also creates an object and a binding.
- On `Portable`, each object keeps one subscriber array for all its properties. Subscribing and disposing copy that array.
- On `Portable`, a change visits every subscriber on that object, including those of other properties.
- Value types are boxed when the property stores them. Delivery unboxes them and adds no allocation of its own.

### Extend or replace it

Your own controls get no generated methods. Write an extension member over `ObserveValue` to get a typed one.

```csharp
using ReactiveUI.Primitives;
using RPF.Reactive;

// Gauge is your own control with a "Level" dependency property of type double.
public static class GaugeObservables
{
    extension(Gauge gauge)
    {
        public IObservable<double> ObserveLevel() =>
            gauge.ObserveValue(Gauge.LevelProperty)
                .Map(static value => (double)value!);
    }
}
```

This works on both backends. It keeps the same first value, threading and disposal rules.

### Differences from WPF

Microsoft's WPF has no `ObserveX()` methods. These points differ between the two backends:

| Point | `Portable` | `WindowsWpf` |
| --- | --- | --- |
| Where `ObserveValue` lives | A method on `DependencyObject` | An extension method in `RPF.Reactive` |
| When the thread is checked | At `ObserveX()` and at `Subscribe` | At `Subscribe` |
| Frozen objects | Throw | Not checked by RPF |
| `Dispose` on another thread | Allowed | Throws `InvalidOperationException` |

### Source

- `src/RPF.Reactive/ObservableProperties.cs`
- `src/RPF.Reactive/DependencyObjectExtensions.cs`
- `src/RPF.WindowsBase/DependencyObject.FrameworkNotifications.cs`
- `src/RPF.Core/ReactivePropertyStore.cs`
- `src/RPF.Reactive.Generators/ObservableModelBuilder.cs`

## See also

- [Observe events](observe-events.md)
- [Combine streams](combine-streams.md)
- [Subscriptions and lifetime](subscriptions-and-lifetime.md)
