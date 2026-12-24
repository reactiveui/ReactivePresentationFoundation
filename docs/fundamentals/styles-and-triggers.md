# Styles and triggers

[Docs](../README.md) > [Fundamentals](README.md) > Styles and triggers

**In one line:** a style is a set of property values that you apply to many elements at once.

A trigger is a rule in a style or a template. It changes property values while a condition is true, or starts an action when an event happens.

## Share a look with a style

A setter is one property and value in a style. `TargetType` says which kind of control the style is for.

```xml
<Window.Resources>
    <Style x:Key="ToolButton" TargetType="Button">
        <Setter Property="Margin" Value="4" />
        <Setter Property="Padding" Value="12,4" />
        <Setter Property="MinWidth" Value="90" />
    </Style>
</Window.Resources>

<Button Style="{StaticResource ToolButton}" Content="Open" />
```

> [!WARNING]
> **Watch out: a local value hides the style.** A value set on the button itself beats the style. See [dependency properties](dependency-properties.md) for the order.

## Style every control of a type

Leave out `x:Key`. The style then applies to every button that can see it. This is an implicit style.

```xml
<Style TargetType="Button">
    <Setter Property="Margin" Value="4" />
</Style>
```

> [!WARNING]
> **Watch out: a keyed style replaces the implicit style.** An element with its own `Style` gets nothing from the implicit one. Use `BasedOn` to keep both.

## Build one style on another

`BasedOn` copies the setters of another style. Your own setters override them.

```xml
<Style x:Key="BigToolButton" TargetType="Button" BasedOn="{StaticResource ToolButton}">
    <Setter Property="FontSize" Value="20" />
</Style>
```

To build on the implicit style for a type, use `BasedOn="{StaticResource {x:Type Button}}"`.

> [!IMPORTANT]
> **Limit: the base style must be in the same dictionary.** In compiled XAML, `BasedOn` does not look in `App.xaml` or the theme. Merge the file that holds it.

## React to a property with a trigger

A property trigger applies its setters while a property of the control has a given value. When the value changes back, the setters are removed.

![One Open button shown three ways. Normal has no active trigger, pointer over matches a trigger on IsMouseOver, and pressed matches a trigger on IsPressed.](../images/fundamentals/button-trigger-states.jpg)

> [!IMPORTANT]
> **Limit: create some triggers in C#.** The portable XAML compiler does not accept `IsMouseOver` or `IsPressed` yet. `IsEnabled`, `IsChecked`, `IsSelected`, `IsExpanded` and `IsKeyboardFocused` work.

```xml
<Style TargetType="TextBox">
    <Style.Triggers>
        <Trigger Property="IsKeyboardFocused" Value="True">
            <Setter Property="Background" Value="LightYellow" />
        </Trigger>
    </Style.Triggers>
</Style>
```

## React to data

A data trigger checks the value of a [data binding](../data/data-binding.md).

```xml
<Style TargetType="TextBlock">
    <Style.Triggers>
        <DataTrigger Binding="{Binding Status}" Value="Failed">
            <Setter Property="Foreground" Value="Red" />
        </DataTrigger>
    </Style.Triggers>
</Style>
```

`MultiTrigger` and `MultiDataTrigger` need all of several conditions to be true.

## Start an animation on an event

An event trigger starts an action when a [routed event](routed-events.md) happens. The action is often a [storyboard](../graphics/animation.md). In C#, you can add an event trigger to an element's `Triggers`.

> [!IMPORTANT]
> **Limit: create event triggers in C#.** The portable XAML compiler does not accept `EventTrigger` or `VisualStateManager` yet. You can also load that XAML at run time.

```csharp
var fadeIn = new Storyboard();
var opacity = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(200));
Storyboard.SetTargetProperty(opacity, new PropertyPath(UIElement.OpacityProperty));
fadeIn.Children.Add(opacity);

var trigger = new EventTrigger(FrameworkElement.LoadedEvent);
trigger.Actions.Add(new BeginStoryboard { Storyboard = fadeIn });
panel.Triggers.Add(trigger);
```

See [animation](../graphics/animation.md).

## Observe a style change

This example observes which style a button has.

```csharp
using ReactiveUI.Primitives;

IDisposable subscription = saveButton.ObserveStyle()
    .Subscribe(static style => Console.WriteLine(style?.TargetType.Name));

subscription.Dispose();
```

## Go deeper

[`Style`, `Setter`, the trigger types and `VisualStateManager`](../reference/system-windows-framework.md) are listed in the reference.

### How it works

A style is sealed when RPF first uses it. After that you cannot change it.

To collect values, RPF reads the `BasedOn` chain first and then the style's own setters. A later setter for the same property wins. Active triggers come from the same list in order, so a later trigger wins.

Each trigger watches its property or binding on the element. When the value changes, RPF collects the values again. `EnterActions` run when a trigger turns on. `ExitActions` run when it turns off.

The implicit style is found by the element's exact type. A class that you derive from `Button` does not get the implicit `Button` style. The search climbs the tree to the application and stops before the theme.

The theme style stays underneath your style. The full order of value sources is in [dependency properties](dependency-properties.md#how-it-works).

A property trigger compares with `Equals` and converts nothing. In C#, give `Value` the property's own type, such as `true` and not `"True"`. A data trigger converts a text `Value` to the type of the bound value.

### Every option

| Member | Type | Default | Effect |
| --- | --- | --- | --- |
| `Style.TargetType` | `Type` | `IFrameworkInputElement` | The types that the style fits. |
| `Style.BasedOn` | `Style?` | `null` | The style to inherit. |
| `Style.Setters`, `Style.Triggers` | collections | Empty | The values and the rules. |
| `Style.Resources` | `ResourceDictionary` | Empty | Resources that the style's users can find. |
| `Style.IsSealed`, `Seal()` | | | Report or force sealing. |
| `Setter.TargetName` | `string?` | `null` | Names a template element. Templates only. |
| `Trigger.SourceName` | `string?` | `null` | Watches a template element. Templates only. |
| `MultiTrigger.Conditions` | collection | Empty | All must match. |
| `TriggerBase.EnterActions`, `ExitActions` | collections | Empty | Actions on each change. |
| `EventSetter` | setter | | Attaches an event handler through a style. |

### Exceptions and edge cases

| Exception | When |
| --- | --- |
| `InvalidOperationException` | You change a sealed style. |
| `ArgumentException` | `BasedOn` is the style itself, or `TargetType` is not a framework element type. |
| `InvalidOperationException` | The `BasedOn` chain loops, or its target types do not fit. |
| `InvalidOperationException` | The style does not fit the element, or a style setter uses `TargetName`. |
| `ArgumentException` | A setter value has the wrong type for its property. |

### Threading

Use a style on its element's thread while you build it. A sealed style no longer belongs to one thread.

### Performance

One style shared by many elements costs less than a local value on each one. RPF caches the implicit style of each element. Each active trigger adds change subscriptions to each element that uses it.

### Extend or replace it

A visual state is a named look of a control, such as `Normal` or `Pressed`. `VisualStateManager` moves a control between states and can animate the change. Control authors define states inside [templates](templates.md).

Triggers are the simpler choice for app styles. Visual states suit custom controls that animate between looks.

```csharp
VisualStateManager.GoToState(myControl, "Pressed", useTransitions: true);
```

Define the groups and states in C# with `VisualStateGroup` and `VisualState`, or in XAML that you load at run time.

`GoToState` reads the groups from the root of the template. For a `UserControl` it reads them from its content. It returns `false` when no group holds the state. Set `VisualStateManager.CustomVisualStateManager` and override `GoToStateCore` to change how states apply.

### Differences from WPF

- Compiled XAML accepts `Trigger`, `DataTrigger`, `MultiTrigger` and `MultiDataTrigger` only. It does not accept `EventTrigger`, `EventSetter` or `VisualStateManager`.
- Compiled trigger values must be plain text that the compiler can convert for that property.
- Compiled `BasedOn` reads only the local dictionary. See [resources](resources.md#go-deeper).

### Source

- `src/RPF.PresentationFramework/Style.cs`
- `src/RPF.PresentationFramework/StyleTriggerEvaluator.cs`
- `src/RPF.PresentationFramework/FrameworkElement.StyleApplication.cs`
- `src/RPF.PresentationFramework/VisualStateManager.cs`

## See also

- [Control templates](templates.md)
- [Resources](resources.md)
- [Data templates](../data/data-templates.md)
