# Dependency properties

[Docs](../README.md) > [Fundamentals](README.md) > Dependency properties

**In one line:** a dependency property is a property that the UI system stores and tracks for you.

Because the system tracks it, a binding, a style or an animation can set it. You can also be told when it changes. Most properties of elements are dependency properties, such as `Width`, `Text` and `Background`.

## Get and set a value

Use them like any other property.

```csharp
button.Width = 120;
double width = button.Width;
```

Behind each one is a static field that identifies it, named after the property with `Property` on the end. You can use it to get, set and clear the value.

```csharp
button.SetValue(FrameworkElement.WidthProperty, 120d);
var width = (double)button.GetValue(FrameworkElement.WidthProperty);
button.ClearValue(FrameworkElement.WidthProperty);
```

A local value is a value that you set on the element itself, in XAML or in C#. `ClearValue` removes it. The property then takes its value from the next source.

## Work out which value wins

Several sources can give a value to one property. The system picks the highest one in this list.

1. A value forced by coercion (a rule that adjusts values, described below).
2. A running animation.
3. A local value, including a binding that you set on the element.
4. A value from a [control template](templates.md).
5. A [style](styles-and-triggers.md) trigger.
6. A style setter.
7. The built-in look of the control, from the [theme](themes.md).
8. A value inherited from a parent element, for some properties such as `FontSize`.
9. The default value of the property.

> [!WARNING]
> **Watch out: a local value hides a style trigger.** A value set directly on a button beats a style trigger that tries to change it. To let the trigger win, move the starting value into a style setter.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    Coerce(["Coercion"]):::model --> Animation(["Running animation"]):::model
    Animation --> Local(["Value on the element, or binding"]):::vm
    Local --> Template(["Control template"]):::view
    Template --> Trigger(["Style trigger"]):::view
    Trigger --> Setter(["Style setter"]):::view
    Setter --> Theme(["Theme"]):::view
    Theme --> Inherited(["Inherited from a parent"]):::neutral
    Inherited --> Fallback(["Default value"]):::neutral
classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

> [!TIP]
> **Use `SetCurrentValue` to keep bindings.** It changes the value without replacing a binding or other source.

## React when a value changes

The reactive way is the shortest. RPF generates an `Observe` method for each built-in dependency property.

```csharp
using ReactiveUI.Primitives;

IDisposable subscription = slider.ObserveValue()
    .Subscribe(value => label.Content = $"{value:0}");

subscription.Dispose();
```

This example shows the slider value in a label.

## Register your own property

Register a dependency property when you write a control and want bindings and styles to work with it. A class that only holds data for a screen does not need one. It uses `INotifyPropertyChanged` instead, as [data binding](../data/data-binding.md) shows.

```csharp
using System.Windows;
using System.Windows.Controls;

public class TemperatureDial : Control
{
    public static readonly DependencyProperty LevelProperty =
        DependencyProperty.Register(
            nameof(Level),
            typeof(double),
            typeof(TemperatureDial),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

    public double Level
    {
        get => (double)GetValue(LevelProperty);
        set => SetValue(LevelProperty, value);
    }
}
```

> [!WARNING]
> **Watch out: logic in the property is skipped.** The system can set the value without calling your setter. Keep the C# property a plain wrapper.

The last argument is the metadata. Metadata is the set of rules for a property: its default value, its callbacks and what it affects.

| Option | What it does |
| --- | --- |
| `AffectsMeasure` | A change makes the layout [measure](layout.md#how-it-works) again. |
| `AffectsArrange` | A change makes the layout arrange again. |
| `AffectsRender` | A change redraws the element. |
| `Inherits` | Child elements take the value from their parent. |
| `BindsTwoWayByDefault` | Bindings update the source as well as the property. |

> [!WARNING]
> **Watch out: a default object is shared.** A default such as `new List<string>()` is one object that every control uses. Use `null` as the default and create the list in your constructor.

## Run code when your property changes

A property changed callback runs after the value changes.

```csharp
public static readonly DependencyProperty TitleProperty =
    DependencyProperty.Register(
        nameof(Title),
        typeof(string),
        typeof(TemperatureDial),
        new PropertyMetadata(string.Empty, OnTitleChanged));

private static void OnTitleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
{
    var dial = (TemperatureDial)d;
    dial.ToolTip = (string)e.NewValue;
}
```

## Check and limit values

Two more callbacks protect a property. Both are advanced and you may not need them.

A validation callback says whether a value is allowed at all. A rejected value throws an exception.

A coercion callback adjusts a value before it is used. It can keep it within limits that depend on other properties.

```csharp
public static readonly DependencyProperty LevelProperty =
    DependencyProperty.Register(
        nameof(Level),
        typeof(double),
        typeof(TemperatureDial),
        new FrameworkPropertyMetadata(0.0, null, CoerceLevel),
        IsFiniteNumber);

private static bool IsFiniteNumber(object value) => double.IsFinite((double)value);

private static object CoerceLevel(DependencyObject d, object value) =>
    Math.Clamp((double)value, 0, 1);
```

Call `CoerceValue(LevelProperty)` when something that the rule depends on changes.

## Make a property read-only

`DependencyProperty.RegisterReadOnly` returns a `DependencyPropertyKey`. Keep the key private and expose only the property field. Then only your class can set the value.

```csharp
private static readonly DependencyPropertyKey IsHotPropertyKey =
    DependencyProperty.RegisterReadOnly(
        "IsHot", typeof(bool), typeof(TemperatureDial), new PropertyMetadata(false));

public static readonly DependencyProperty IsHotProperty = IsHotPropertyKey.DependencyProperty;
```

## Change the metadata of a base property

`OverrideMetadata` gives your class its own default for a property it inherits. Call it from a static constructor. `AddOwner` adds your class as another owner of an existing property.

## Freeze an object

A `Freezable` is an object that you can make unchangeable. Brushes and geometries are examples. Freezing is making such an object unchangeable, with `Freeze`.

```csharp
var brush = new SolidColorBrush(Colors.Teal);
brush.Freeze();
```

A frozen object uses less work to draw, and any thread can read it. `CanFreeze` tells you whether freezing is possible. `IsFrozen` tells you whether it happened.

> [!NOTE]
> **A frozen object cannot change.** Call `Clone` to get a copy that you can edit.

## Go deeper

### How it works

Each `DependencyObject` keeps its values in separate layers, one for each source. A layer is a dictionary that is created when its source first writes. An object with no set values reads the metadata default.

To work out a value, RPF takes the first layer that holds one. It then applies any running animation, and then the coercion callback.

| Order | Source | `BaseValueSource` |
| --- | --- | --- |
| 1 | Coercion callback | Flag `IsCoerced` |
| 2 | Animation | Flag `IsAnimated` |
| 3 | Local value, binding or resource reference | `Local` |
| 4 | Trigger in the template that created the element | `ParentTemplateTrigger` |
| 5 | Value set by the template that created the element | `ParentTemplate` |
| 6 | Trigger in the element's style | `StyleTrigger` |
| 7 | Trigger in the element's own template | `TemplateTrigger` |
| 8 | Style setter | `Style` |
| 9 | Theme style | `ThemeStyle` |
| 10 | Inherited from a parent | `Inherited` |
| 11 | Metadata default | `Default` |

An implicit style is the source of the `Style` property only. Its value source is `ImplicitReference`. Theme triggers share the setter layer, so an explicit style setter overrides them.

`DependencyPropertyHelper.GetValueSource(element, property)` tells you which row won. It also reports the `IsExpression`, `IsCoerced` and `IsCurrent` flags.

A change callback runs only when the value differs. Value types and `string` compare with `Equals`. Other reference types compare by reference.

### Every option

| Member | Effect |
| --- | --- |
| `GetValue(property)` | Returns the winning value. |
| `ReadLocalValue(property)` | Returns the local value, or `DependencyProperty.UnsetValue`. |
| `HasLocalValue(property)` | Says whether a local value exists. RPF adds this member. |
| `SetCurrentValue(property, value)` | Changes the value and keeps its source. `UnsetValue` clears the local value. |
| `ClearValue(property)` | Removes the local value. |
| `CoerceValue(property)` | Runs the coercion callback again. |
| `InvalidateProperty(property)` | Works out the value again, including its binding. |
| `GetLocalValueEnumerator()` | Lists the local values. |
| `SetTemplateValue`, `ClearTemplateValue`, `HasTemplateValue` | Write or check the template layer. RPF adds these members. |
| `OnPropertyChanged(args)` | Override it to see every change on your class. |

`FrameworkPropertyMetadata` options beyond the table above:

| Option | Effect |
| --- | --- |
| `AffectsParentMeasure`, `AffectsParentArrange` | A change invalidates the visual parent's layout. |
| `OverridesInheritanceBehavior` | The inherited value can cross an inheritance boundary. |
| `NotDataBindable` | The property does not accept a binding. |
| `SubPropertiesDoNotAffectRender` | A change inside the same `Freezable` repaints it and records no new drawing. |

See the type rows in [WindowsBase](../reference/windows-base.md) and [the framework core types](../reference/system-windows-framework.md).

### Metadata overrides

`OverrideMetadata` merges your metadata with the metadata of the base type.

| Part | Result |
| --- | --- |
| Default value | Yours if you set one, otherwise the base value. |
| `PropertyChangedCallback` | Both run, the base callback first. |
| `CoerceValueCallback` | Yours replaces the base callback. |
| Layout and render flags | Combined with the base flags. |

A read-only property needs its key: `OverrideMetadata(type, metadata, key)`.

### Exceptions and edge cases

| Exception | When |
| --- | --- |
| `ArgumentException` | `SetValue` gets a value of the wrong type, including `null` for a value type. |
| `ArgumentException` | The validation callback rejects a value. |
| `ArgumentException` | One owner registers the same name twice, or the name is empty. |
| `ArgumentException` | A default fails validation, has the wrong type or is bound to one thread. |
| `ArgumentException` | A type overrides metadata twice, or reuses a metadata object. |
| `ArgumentException` | The override metadata is less derived than the base metadata. |
| `InvalidOperationException` | `SetValue`, `ClearValue` or `OverrideMetadata` targets a read-only property without its key. |
| `InvalidOperationException` | You change a metadata object after registration. |
| `InvalidOperationException` | Another thread changes a value. |
| `InvalidOperationException` | You change a frozen object, or call `Freeze` when `CanFreeze` is `false`. |

- A value type with no default gets `default(T)`. That value must pass your validation callback.
- A `Freezable` default is frozen when you register it.
- A coercion callback that returns `UnsetValue` keeps the previous value.

### Threading

A `DependencyObject` belongs to the thread that created it. Call its value members on that thread. A frozen `Freezable` is safe to read from any thread. Registration is safe from any thread.

### Performance

- The value API takes `object`, so a `double` or other value type is boxed when you set it.
- Metadata lookup is cached for each runtime type.
- On a `FrameworkElement`, a property registered without `FrameworkPropertyMetadataOptions` invalidates measure on every change.

> [!TIP]
> **Pass the layout flags you need.** Register your property with a `FrameworkPropertyMetadata`. Pass `FrameworkPropertyMetadataOptions.None` when it needs no layout work.

### Differences from WPF

- WPF invalidates layout only for the `Affects` flags. RPF also measures again for plain `PropertyMetadata`, as the list above says.
- `HasLocalValue`, `SetTemplateValue`, `ClearTemplateValue` and `HasTemplateValue` are RPF additions.

### Source

- `src/RPF.WindowsBase/DependencyProperty.cs`
- `src/RPF.WindowsBase/DependencyObject.cs`
- `src/RPF.WindowsBase/DependencyObject.ValueSource.cs`
- `src/RPF.WindowsBase/PropertyMetadata.cs`
- `src/RPF.PresentationFramework/FrameworkPropertyMetadata.cs`
- `src/RPF.PresentationFramework/FrameworkElement.StyleApplication.cs`

## See also

- [Attached properties](attached-properties.md)
- [Styles and triggers](styles-and-triggers.md)
- [Data binding](../data/data-binding.md)
- [Observable properties](../reactive/README.md)
