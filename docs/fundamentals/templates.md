# Control templates

[Docs](../README.md) > [Fundamentals](README.md) > Control templates

**In one line:** a control template is the tree of elements that draws a control.

Replacing it changes how the control looks, not what it does.

## Replace the look of a button

```xml
<Window.Resources>
    <ControlTemplate x:Key="PillButton" TargetType="Button">
        <Border Background="{TemplateBinding Background}"
                Padding="{TemplateBinding Padding}"
                CornerRadius="12">
            <ContentPresenter HorizontalAlignment="Center"
                              VerticalAlignment="Center" />
        </Border>
    </ControlTemplate>
</Window.Resources>

<Button Template="{StaticResource PillButton}"
        Background="LightSteelBlue"
        Padding="16,4"
        Content="Save" />
```

It still raises `Click` and still works with the keyboard.

## Use the control's own values

`TemplateBinding` is a markup extension that copies a property of the control into an element of its template. `Background="{TemplateBinding Background}"` uses the button's background on the border.

## Show the content

A `ContentPresenter` is the placeholder where a control puts its `Content`.

> [!WARNING]
> **Watch out: no `ContentPresenter`, no text.** Leave it out and the button shows no text.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    Button(["Button"]):::view -->|"Template"| Template(["ControlTemplate"]):::neutral
    Template --> Border(["Border"]):::view
    Border --> Presenter(["ContentPresenter"]):::view
    Button -.->|"Background, Padding"| Border
    Button -.->|"Content"| Presenter
classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

## React inside the template

Give an element of the template a name with `x:Name`. Then point a [trigger](styles-and-triggers.md) setter at it with `TargetName`.

> [!IMPORTANT]
> **Limit: create some triggers in C#.** The portable XAML compiler does not accept `IsMouseOver` or `IsPressed` yet. `IsEnabled` and `IsKeyboardFocused` work. You can also load the template at run time.

```xml
<ControlTemplate x:Key="FocusButton" TargetType="Button">
    <Border x:Name="Frame" Background="LightSteelBlue" BorderThickness="2">
        <ContentPresenter />
    </Border>
    <ControlTemplate.Triggers>
        <Trigger Property="IsEnabled" Value="False">
            <Setter TargetName="Frame" Property="Opacity" Value="0.5" />
        </Trigger>
        <Trigger Property="IsKeyboardFocused" Value="True">
            <Setter TargetName="Frame" Property="BorderBrush" Value="Black" />
        </Trigger>
    </ControlTemplate.Triggers>
</ControlTemplate>
```

> [!TIP]
> **Show keyboard focus in every template.** Keyboard users need it.

## Apply a template through a style

Set `Template` in a [style](styles-and-triggers.md) to change every control of a type.

```xml
<Style TargetType="Button">
    <Setter Property="Template" Value="{StaticResource PillButton}" />
</Style>
```

## Observe the template

This example observes which template a button has.

```csharp
using ReactiveUI.Primitives;

IDisposable subscription = saveButton.ObserveTemplate()
    .Subscribe(static template => Console.WriteLine(template?.TargetType.Name));

subscription.Dispose();
```

## Show your own data

A control template is for controls. To choose how one object of your data looks, use a [data template](../data/data-templates.md).

## Go deeper

[`ControlTemplate`](../reference/system-windows-controls.md) and [`FrameworkTemplate`](../reference/system-windows-framework.md) are listed in the reference.

### How it works

A control builds its template the first time it is measured. You can call `ApplyTemplate()` to build it earlier. The method returns `true` only when that call built it.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    Create(["Create the elements"]):::view --> Triggers(["Apply template triggers"]):::neutral
    Triggers --> Hook(["OnApplyTemplate"]):::vm
    Hook --> State(["Set the visual state"]):::neutral
classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

The root joins the control before its children are created. Each element gets the control as its `TemplatedParent`.

A new `Template` removes the old elements. The next measure builds the new ones, and `OnApplyTemplate` runs again. A template is sealed when a control first uses it, except one that uses your `Factory`.

Compiled XAML turns a template into a C# factory, so nothing parses XAML at run time. It turns `TemplateBinding` into a binding to the templated parent. It accepts a property name only.

### Every option

| Member | Type | Default | Effect |
| --- | --- | --- | --- |
| `TargetType` | `Type?` | `null`, treated as `Control` | The control type that the template fits. |
| `Triggers` | collection | Empty | Rules for the template's elements. |
| `Resources` | `ResourceDictionary` | Empty | Resources visible inside the control. |
| `VisualTree` | `FrameworkElementFactory` | `null` | The elements, described in C#. |
| `Factory` | `Func<Control, FrameworkElement>` | `null` | Your own method that builds the elements. |
| `LoadContent()` | `DependencyObject` | | Builds a copy outside any control. |
| `FindName(name, control)` | `object` | | Finds a named element in one control. |
| `Control.TemplateRoot` | `FrameworkElement?` | `null` | The root element. Protected. |

### Exceptions and edge cases

| Exception or result | When |
| --- | --- |
| `ArgumentException` | `TargetType` does not derive from `Control`, or the template does not fit the control. |
| `InvalidOperationException` | You change a sealed template. |
| `InvalidOperationException` | `FindName` names a control that does not use this template. |
| `ArgumentException` | The `VisualTree` root is a content element, not a framework element. |
| `null` | `GetTemplateChild` finds no element with that name. |

`TemplatePart` documents a part. Nothing checks that a template has it.

### Performance

Each control builds its own copy of the elements. A control that is never measured builds nothing. A deep template on many items costs memory and layout time.

### Extend or replace it

A template part is an element that a control expects to find in its template by name. A slider looks for `PART_Track`, for example. If the part is missing, that behavior does not work.

In your own control, find parts in `OnApplyTemplate`:

```csharp
[TemplatePart(Name = PartButton, Type = typeof(Button))]
public class Counter : Control
{
    private const string PartButton = "PART_Button";
    private Button? _button;

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        if (_button is not null)
        {
            _button.Click -= OnPartClicked;
        }

        _button = GetTemplateChild(PartButton) as Button;

        if (_button is not null)
        {
            _button.Click += OnPartClicked;
        }
    }

    private void OnPartClicked(object sender, RoutedEventArgs e) => Count++;

    public int Count { get; private set; }
}
```

> [!NOTE]
> **Detach from the old part first.** A template can be applied again. A missing part must not crash the control.

`FrameworkElementFactory` is a class that describes an element for a template to create later. It is an older way to build a template in C#. Use XAML when the compiler accepts what you need.

```csharp
var border = new FrameworkElementFactory(typeof(Border));
border.SetValue(Border.CornerRadiusProperty, new CornerRadius(12));
border.AppendChild(new FrameworkElementFactory(typeof(ContentPresenter)));

saveButton.Template = new ControlTemplate(typeof(Button)) { VisualTree = border };
```

Each built-in control gets its default template from the [theme](themes.md). In WPF, a custom control library provides its own defaults in a `Themes/Generic.xaml` file. Each control also calls `DefaultStyleKeyProperty.OverrideMetadata` in a static constructor.

### Differences from WPF

- On the `Portable` backend, `Themes/Generic.xaml` does not give your controls default styles by itself. Merge it into the [application resources](resources.md), where its styles apply by type.
- Compiled XAML accepts fewer template triggers. See [styles and triggers](styles-and-triggers.md#go-deeper).
- A `StaticResource` in a compiled template reads only the dictionary that holds the template.

### Source

- `src/RPF.PresentationFramework/Control.cs`
- `src/RPF.PresentationFramework/ControlTemplate.cs`
- `src/RPF.PresentationFramework/FrameworkTemplate.cs`
- `src/RPF.PresentationFramework/TemplateTriggerEvaluator.cs`

## See also

- [Styles and triggers](styles-and-triggers.md)
- [Element trees](trees.md)
- [Data templates](../data/data-templates.md)
