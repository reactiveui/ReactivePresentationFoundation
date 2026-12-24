# Custom controls

[Docs](../README.md) > [Controls](README.md) > Custom controls

**In one line:** a custom control is your own `Control` class whose look others can replace.

Use one when you share a control or want full restyling.

> [!TIP]
> To group existing controls inside one app, a **[UserControl](user-control.md)** is easier.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    Need(["What do you need?"]):::neutral
    Need -->|"Group controls in one app"| User(["Derive from UserControl"]):::vm
    Need -->|"A look others can replace"| Custom(["Derive from Control"]):::vm
    Custom -->|"Draws its own shapes"| Render(["Override OnRender"]):::vm
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

This page is for readers who already know [XAML, styles and templates](../fundamentals/README.md).

## Plan the three parts

1. A class that holds the behavior.
2. A default style that holds the look.
3. Named parts in the look that the class uses.

## Write the class

This control shows a number with a button that resets it.

```csharp
namespace MyApp.Controls;

[TemplatePart(Name = ResetPartName, Type = typeof(Button))]
public class Counter : Control
{
    private const string ResetPartName = "PART_Reset";

    public static readonly DependencyProperty CountProperty = DependencyProperty.Register(
        nameof(Count), typeof(int), typeof(Counter), new PropertyMetadata(0));

    private Button? reset;

    public int Count
    {
        get => (int)GetValue(CountProperty);
        set => SetValue(CountProperty, value);
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        if (reset is not null)
        {
            reset.Click -= OnReset;
        }

        reset = GetTemplateChild(ResetPartName) as Button;
        if (reset is not null)
        {
            reset.Click += OnReset;
        }
    }

    private void OnReset(object sender, RoutedEventArgs e) => Count = 0;
}
```

- `Count` is a dependency property, so bindings and styles work with it.
- `OnApplyTemplate` runs each time a template is applied. Remove the old handler before adding a new one.
- Treat each [template part](../fundamentals/templates.md) as optional, so a replacement template cannot crash the control.

## Write the default style

Put the style in your application's resources. A style with a `TargetType` and no key applies to every control of that type.

> [!IMPORTANT]
> **Limit: `Themes/Generic.xaml` is not loaded.** WPF lets a control library keep default styles in that file. The `Portable` backend does not load it by itself and has no public way to register it. Each app that uses your library must add the style.

```xml
<!-- App.xaml -->
<Application x:Class="MyApp.App"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:local="clr-namespace:MyApp.Controls"
             StartupUri="MainWindow.xaml">
    <Application.Resources>
        <Style TargetType="{x:Type local:Counter}">
            <Setter Property="Padding" Value="8" />
            <Setter Property="Template">
                <Setter.Value>
                    <ControlTemplate TargetType="{x:Type local:Counter}">
                        <Border Background="{TemplateBinding Background}" Padding="{TemplateBinding Padding}">
                            <StackPanel Orientation="Horizontal">
                                <TextBlock Text="{Binding Count, RelativeSource={RelativeSource TemplatedParent}}" />
                                <Button x:Name="PART_Reset" Content="Reset" Margin="8,0,0,0" />
                            </StackPanel>
                        </Border>
                    </ControlTemplate>
                </Setter.Value>
            </Setter>
        </Style>
    </Application.Resources>
</Application>
```

The template uses [`TemplateBinding`](../fundamentals/templates.md). `RelativeSource TemplatedParent` binds to the control that uses the template.

## Use the control

```xml
<controls:Counter Count="5" xmlns:controls="clr-namespace:MyApp.Controls" />
```

## Raise your own routed event

Add these members to the class, so parent elements can handle the event.

```csharp
public static readonly RoutedEvent ResetRequestedEvent = EventManager.RegisterRoutedEvent(
    nameof(ResetRequested), RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(Counter));

public event RoutedEventHandler ResetRequested
{
    add => AddHandler(ResetRequestedEvent, value);
    remove => RemoveHandler(ResetRequestedEvent, value);
}
```

Raise it with `RaiseEvent(new RoutedEventArgs(ResetRequestedEvent, this))`.

## Observe your control

For your own property, use `ObserveValue`. This example writes each new `Count`.

```csharp
using ReactiveUI.Primitives;
using RPF.Reactive;

var subscription = counter.ObserveValue(Counter.CountProperty)
    .Subscribe(static value => Console.WriteLine(value));
```

## Draw it yourself

For controls such as gauges, override `OnRender` and draw with the [drawing context](../graphics/drawings-and-visuals.md). Register properties that change the drawing with `FrameworkPropertyMetadataOptions.AffectsRender`, so RPF redraws.

## Go deeper

`Control` is the usual base class. See the [`Control` reference row](../reference/system-windows-controls.md#base-classes-and-templates).

### How it works

A control gets its theme style from its `DefaultStyleKey`, then your app styles override it. A style in resources with no key applies only to the exact type, not to a derived type.

When layout first needs the template, `ApplyTemplate` runs these steps.

1. Build the template tree and make it a child of the control.
2. Set `TemplatedParent` and bind `TemplateBinding` values.
3. Attach the template triggers.
4. Call `OnApplyTemplate`.
5. Move to the current visual state, without transitions.

Setting a new `Template` removes the old tree. It builds the next one at the next layout.

#### Visual states

`VisualStateManager.GoToState` moves between states that your template declares. `Control` itself drives only `Valid`, `InvalidFocused` and `InvalidUnfocused`. It does so only if the template has state groups. Call `GoToState` for your own states when your properties change.

### Every option

#### Default values

| Property | Default |
| --- | --- |
| `Template` | `null` |
| `Background`, `BorderBrush` | `null` |
| `Foreground` | Inherited, and reads as black when unset |
| `BorderThickness`, `Padding` | `0` |
| `HorizontalContentAlignment`, `VerticalContentAlignment` | `Left`, `Top` |
| `Focusable`, `IsTabStop` | `true` |
| `FontFamily`, `FontSize` | The system message font |

A control with no template measures as zero size and draws nothing.

### Exceptions and edge cases

| Case | Result |
| --- | --- |
| A code-built template returns an element that has a parent | `InvalidOperationException` |
| `GetTemplateChild` with a missing name | Returns `null`. |
| A call from another thread | `InvalidOperationException` |

### Extend or replace it

| Override | Use it for |
| --- | --- |
| `OnApplyTemplate` | Find template parts. |
| `OnTemplateChanged` | React to a new template. |
| `MeasureOverride`, `ArrangeOverride` | Size a control that has no template. |
| `OnRender` | Draw it yourself. |
| `OnCreateAutomationPeer` | Make it visible to screen readers. |

State the parts with `[TemplatePart]`. Declare visual states with `[TemplateVisualState]`. Both attributes describe your contract to people and tools.

### Differences from WPF

- The `Portable` backend loads theme dictionaries only for RPF's own assemblies. The method that registers them is internal.
- If you copy a WPF control that overrides `DefaultStyleKey` to its own type, it has no theme style. Add the style to the app resources.
- A control derived from `Button` that keeps the inherited key looks like a `Button`.

### Source

- `src/RPF.PresentationFramework/Control.cs`
- `src/RPF.PresentationFramework/Control.TemplateConstruction.cs`
- `src/RPF.PresentationFramework/DefaultControlStyle.cs`
- `src/RPF.PresentationFramework/SystemResources.cs`

## See also

- [UserControl](user-control.md)
- [ContentControl](content-control.md)
- [Adorners](adorners.md)
