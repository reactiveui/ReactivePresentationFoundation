# Attached properties

[Docs](../README.md) > [Fundamentals](README.md) > Attached properties

**In one line:** an attached property is a dependency property that one class defines and you set on another element.

A common use is to tell a parent panel where a child should go. A `Button` has no row of its own. `Grid` defines `Grid.Row`, and you set it on the button.

## Use an attached property

Write the owner class, a dot and the property name.

```xml
<Grid>
    <Grid.RowDefinitions>
        <RowDefinition Height="Auto" />
        <RowDefinition Height="*" />
    </Grid.RowDefinitions>
    <TextBlock Grid.Row="0" Text="Title" />
    <Button Grid.Row="1" Content="Press" />
</Grid>
```

In C#, call the static `Set` and `Get` methods of the owner class.

```csharp
Grid.SetRow(button, 1);
int row = Grid.GetRow(button);
```

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    owner(["1. Grid defines the Row property"]):::neutral
    value(["2. The Button stores the value Row = 1"]):::model
    panel(["3. The parent Grid reads it and places the Button"]):::view
    owner -->|"you set it on a child"| value
    value -->|"layout"| panel
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

## Find the property you need

| Property | What it does |
| --- | --- |
| `Grid.Row`, `Grid.Column` | Put a child in a grid cell. |
| `Grid.RowSpan`, `Grid.ColumnSpan` | Stretch a child over several cells. |
| `DockPanel.Dock` | Dock a child to one side. |
| `Canvas.Left`, `Canvas.Top` | Place a child at a point. |
| `Panel.ZIndex` | Draw a child above or below its siblings. |
| `ScrollViewer.VerticalScrollBarVisibility` | Control the scroll bar of a list or text box. |
| `KeyboardNavigation.TabNavigation` | Control how Tab moves inside an element. |
| `ToolTipService.InitialShowDelay` | Time before a tool tip shows. |

The [layout](layout.md) page shows how panels use the first four.

## Create your own attached property

Register an attached property with `DependencyProperty.RegisterAttached`.

> [!NOTE]
> **Add static `Get` and `Set` methods.** Name them after the property. The XAML compiler finds them by name.

```csharp
using System.Windows;

namespace HelloApp;

public static class Hints
{
    public static readonly DependencyProperty TextProperty =
        DependencyProperty.RegisterAttached(
            "Text",
            typeof(string),
            typeof(Hints),
            new PropertyMetadata(string.Empty));

    public static string GetText(DependencyObject element) =>
        (string)element.GetValue(TextProperty);

    public static void SetText(DependencyObject element, string value) =>
        element.SetValue(TextProperty, value);
}
```

Use it from XAML with your namespace prefix:

```xml
<TextBox xmlns:local="clr-namespace:HelloApp"
         local:Hints.Text="Type your name" />
```

Bindings and styles work with attached properties too. The [metadata options and callbacks](dependency-properties.md#register-your-own-property) of dependency properties also apply.

## React when an attached value changes

RPF generates a static `Observe` method for each built-in attached property. It takes the element you want to watch.

```csharp
using ReactiveUI.Primitives;

IDisposable subscription = Grid.ObserveRow(button)
    .Subscribe(static row => Console.WriteLine($"Row {row}"));

subscription.Dispose();
```

For your own property, use `element.ObserveValue(Hints.TextProperty)`. It comes from the `RPF.Reactive` namespace and gives `IObservable<object?>`.

## Go deeper

### How it works

`RegisterAttached` creates the same [`DependencyProperty`](../reference/windows-base.md) as `Register`. Two things differ.

- The metadata you pass becomes the default metadata. It applies to every `DependencyObject`, not only to the owner class.
- You write static `Get` and `Set` methods instead of an instance property.

The value is stored on the element you set it on. The owner class stores nothing. [Value precedence](dependency-properties.md#go-deeper) is the same as for any dependency property.

For your own attached property, the portable XAML compiler uses these members.

| XAML value | Generated code uses |
| --- | --- |
| Text such as `"Type your name"` | The `Get` and `Set` methods. RPF converts the text to the getter's type. |
| `{x:Static ...}` | The `Set` method. |
| `{Binding}`, `{TemplateBinding}`, `{StaticResource}`, `{DynamicResource}` | The `TextProperty` field. |

So name the field `TextProperty` and make both methods `public static`.

### Every option

| Registration | Effect |
| --- | --- |
| `RegisterAttached` | A value that any code can set. |
| `RegisterAttachedReadOnly` | Returns a `DependencyPropertyKey`. Only code with the key can set the value. |
| `AddOwner` | Lets another class expose the same property. |

A panel reads an attached property from its children. Register such a property with `AffectsParentMeasure` or `AffectsParentArrange`, so the panel lays out again.

```csharp
new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsParentArrange)
```

### Exceptions and edge cases

- `GetValue` on an element that never had a value returns the default.
- `OverrideMetadata` works on an attached property, once for each type.
- Registration and value errors are the same as for [dependency properties](dependency-properties.md#exceptions-and-edge-cases).

### Extend or replace it

A property changed callback lets an attached property add behavior to any element. This example selects all text when a text box gets focus.

```csharp
public static readonly DependencyProperty SelectAllOnFocusProperty =
    DependencyProperty.RegisterAttached(
        "SelectAllOnFocus",
        typeof(bool),
        typeof(Hints),
        new PropertyMetadata(false, OnSelectAllOnFocusChanged));

public static bool GetSelectAllOnFocus(DependencyObject element) =>
    (bool)element.GetValue(SelectAllOnFocusProperty);

public static void SetSelectAllOnFocus(DependencyObject element, bool value) =>
    element.SetValue(SelectAllOnFocusProperty, value);

private static void OnSelectAllOnFocusChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
{
    var box = (TextBox)d;
    box.GotKeyboardFocus -= SelectAll;
    if ((bool)e.NewValue)
    {
        box.GotKeyboardFocus += SelectAll;
    }
}

private static void SelectAll(object sender, KeyboardFocusChangedEventArgs e) =>
    ((TextBox)sender).SelectAll();
```

The cast in this example throws `InvalidCastException` if you set the property on another kind of element.

### Source

- `src/RPF.WindowsBase/DependencyProperty.cs`
- `src/RPF.Xaml.Compiler/AttributeEmitter.cs`
- `src/RPF.Reactive/DependencyObjectExtensions.cs`

## See also

- [Dependency properties](dependency-properties.md)
- [Layout](layout.md)
- [XAML](xaml.md)
