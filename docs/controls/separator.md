# Separator

[Docs](../README.md) > [Controls](README.md) > Separator

**In one line:** A `Separator` draws a thin line between groups of items.

## Separate menu items

```xml
<Menu>
    <MenuItem Header="_File">
        <MenuItem Header="_Open" />
        <MenuItem Header="_Save" />
        <Separator />
        <MenuItem Header="E_xit" />
    </MenuItem>
</Menu>
```

## Separate tool bar buttons

> [!IMPORTANT]
> **Limit: create `ToolBar` in C#.** The portable XAML compiler does not accept `ToolBar` yet.

```csharp
var tools = new ToolBar();
tools.Items.Add(new Button { Content = "Cut" });
tools.Items.Add(new Button { Content = "Copy" });
tools.Items.Add(new Separator());
tools.Items.Add(new Button { Content = "Undo" });
```

The menu or tool bar gives the line the right look and direction.

![A File menu with a horizontal Separator line above Exit, and a tool bar with a vertical Separator line between the Copy and Undo buttons.](../images/controls/separator-in-menu-and-tool-bar.jpg)

## Separate other elements

```xml
<StackPanel>
    <TextBlock Text="Account" />
    <Separator Margin="0,8" />
    <TextBlock Text="Privacy" />
</StackPanel>
```

## Change the line

Set `Background` for the color and `Margin` for the space around it.

```xml
<Separator Background="SteelBlue" Margin="0,12" />
```

`Separator` has no events or properties of its own. For a line with a title, use a [GroupBox](group-box.md).

## Go deeper

See the [`Separator` reference row](../reference/system-windows-controls.md).

### How it works

`Separator` derives from `Control`. Its `IsEnabled` defaults to `false`.

A menu, tool bar or status bar gives the line its own style, unless you set a `Style` yourself. Each has a `SeparatorStyleKey`: `MenuItem`, `ToolBar` and `StatusBar`.

The default Aero2 style draws a 1 unit line with a margin of 2 above and below. It is not focusable.

A menu accepts only `MenuItem` and `Separator` containers. Another container throws `InvalidOperationException`.

### Extend or replace it

To restyle the separators in a menu, define a style with the key `MenuItem.SeparatorStyleKey`. UI Automation reports the control type `Separator` and leaves it out of the content view.

### Source

- `src/RPF.PresentationFramework/Separator.cs`
- `src/RPF.PresentationFramework.Aero2/Themes/Aero2/SeparatorStyles.cs`

## See also

- [Menu](menu.md)
- [ToolBar](tool-bar.md)
