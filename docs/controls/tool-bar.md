# ToolBar and ToolBarTray

[Docs](../README.md) > [Controls](README.md) > ToolBar and ToolBarTray

**In one line:** A `ToolBar` is a strip of buttons for common actions.

A `ToolBarTray` holds one or more tool bars and lets the user move them.

A [Menu](menu.md) with a tool bar is the usual choice for a desktop app.

> [!TIP]
> For application actions, **bind each button's `Command`** to your view model. The menu and tool bar then share one action.

## Make a tool bar

Put a named layout panel in your window:

```xml
<DockPanel x:Name="Root">
    <TextBox />
</DockPanel>
```

Then create the tool bar in C#.

> [!IMPORTANT]
> **Limit: create `ToolBar` in C#.** The portable XAML compiler does not accept `ToolBar` or `ToolBarTray` yet.

```csharp
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

var save = new Button { Content = "Save" };
save.Click += OnSave;

var toolBar = new ToolBar();
toolBar.Items.Add(save);
toolBar.Items.Add(new Separator());
toolBar.Items.Add(new ToggleButton { Content = "Bold" });

var tray = new ToolBarTray();
tray.ToolBars.Add(toolBar);
DockPanel.SetDock(tray, Dock.Top);
Root.Children.Insert(0, tray);
```

The tray goes first, so the text box fills the space that is left.

![A tool bar at the top of a window with a grip, a Save button, a separator, a Bold button and an overflow button.](../images/controls/tool-bar-parts.jpg)

A tool bar gives its buttons, check boxes, radio buttons, combo boxes and text boxes a flat look. You do not need to style them.

See [Button](button.md), [ToggleButton](toggle-button.md) and [commands](../fundamentals/commands.md).

## Arrange several tool bars

A band is one row in a horizontal tray. `Band` picks the row. `BandIndex` picks the position in the row.

```csharp
tray.ToolBars.Add(new ToolBar { Band = 0, BandIndex = 1 });
tray.ToolBars.Add(new ToolBar { Band = 1 });
```

The user can drag the grip at the start of a tool bar to move it within a row or to another row. Set `tray.IsLocked = true` to stop this.

## Handle too many buttons

When a tool bar is too narrow, the extra items move into an overflow menu behind an arrow. Choose how each item behaves with `ToolBar.SetOverflowMode`:

| Value | Behavior |
| --- | --- |
| `AsNeeded` (default) | Moves to overflow when space runs out. |
| `Never` | Stays on the bar. |
| `Always` | Always sits in the overflow. |

```csharp
var settings = new Button { Content = "Settings" };
ToolBar.SetOverflowMode(settings, OverflowMode.Always);
toolBar.Items.Add(settings);
```

## Stand a tray upright

```csharp
var side = new ToolBarTray { Orientation = Orientation.Vertical };
DockPanel.SetDock(side, Dock.Left);
```

## Look up the members you use most

| Member | What it does |
| --- | --- |
| `ToolBar.Band`, `BandIndex` | Row and position in a tray. |
| `ToolBar.OverflowMode` | When an item moves to the overflow. |
| `ToolBar.IsOverflowOpen` | Shows or hides the overflow. |
| `ToolBar.HasOverflowItems` | `true` when items did not fit. |
| `ToolBarTray.IsLocked` | Stops dragging. |
| `ToolBarTray.Orientation` | Horizontal or vertical. |
| `ToolBarTray.Background` | The color behind the tool bars. |

## Observe it reactively

This example writes a line when items stop fitting on the bar.

```csharp
using System.Diagnostics;
using System.Windows.Controls;
using ReactiveUI.Primitives;

var overflow = toolBar.ObserveHasOverflowItems()
    .Subscribe(static hasOverflow => Debug.WriteLine($"Overflow: {hasOverflow}"));
```

Also useful: `ObserveIsOverflowOpen()`, `ObserveBand()` and `ToolBar.ObserveIsOverflowItem(element)`.

## Go deeper

See the [reference rows](../reference/system-windows-controls.md) for `ToolBar` and `ToolBarTray`.

### How it works

`ToolBar` is a `HeaderedItemsControl`. Its `ToolBarPanel` measures the items in two passes. First come the items set to `Never` or `Always`. Then come the `AsNeeded` items, placed while they fit.

The first `AsNeeded` item that does not fit goes to overflow, and so does every later one. Items in overflow wrap in a `ToolBarOverflowPanel`. The default theme wraps at 200 units. Separators never show in the overflow.

The tray measures one band at a time. Each tool bar gets the length left after the shortest lengths of the others.

The overflow closes on Escape, on a press on the bar, or when a button among its items is clicked. That includes check boxes and radio buttons. Hints are off while it is open.

A tool bar is its own focus scope. Clicking it does not move focus away from your text box.

### Styles the bar applies

The bar gives these exact types its own style, unless you set one: `Button`, `ToggleButton`, `CheckBox`, `RadioButton`, `ComboBox`, `TextBox`, `Menu` and `Separator`. The keys are `ToolBar.ButtonStyleKey` and so on. A subclass of these types keeps its normal style.

### Every option

| Member | Type | Default | Effect |
| --- | --- | --- | --- |
| `Band`, `BandIndex` | `int` | 0, 0 | Row and position. |
| `ToolBar.OverflowMode` | attached | `AsNeeded` | Where an item may go. |
| `IsOverflowOpen` | `bool` | `false` | Opens the overflow. Binds two ways. |
| `HasOverflowItems` | `bool`, read-only | `false` | Some item is in overflow. |
| `Orientation` | read-only | `Horizontal` | Copied from the tray. |
| `ToolBarTray.IsLocked` | attached, inherited | `false` | Hides the grips. |

> [!WARNING]
> **Watch out: the tray renumbers bands.** It rewrites `Band` and `BandIndex` as 0, 1, 2 and so on. Do not expect your numbers to stay.

### Keyboard and accessibility

Arrows and Tab cycle inside the bar. Home and End move to the first or last item. The automation peer reports the tool bar type.

### Exceptions and edge cases

| Case | Result |
| --- | --- |
| A template part of the wrong type | `NotSupportedException`. |
| Something other than a `ToolBar` added to a tray | `ArgumentException`. |
| Text added to a tray | `InvalidOperationException`. |
| An undefined `OverflowMode` | `ArgumentException`. |
| `IsOverflowOpen` set before load | Stays `false`, then opens after load. |

### Extend or replace it

| Part | Type |
| --- | --- |
| `PART_ToolBarPanel` | `ToolBarPanel` |
| `PART_ToolBarOverflowPanel` | `ToolBarOverflowPanel` |

`ToolBarOverflowPanel.WrapWidth` sets the overflow width. The default, `NaN`, uses the room available. A grip is a `Thumb`, and the tray moves a tool bar when it is dragged.

### Source

- `src/RPF.PresentationFramework/Controls/ToolBar.cs`
- `src/RPF.PresentationFramework/Controls/ToolBarTray.cs`, `ToolBarTray.Bands.cs` and `ToolBarTray.Drag.cs`
- `src/RPF.PresentationFramework/ToolBarPanel.cs`
- `src/RPF.PresentationFramework/ToolBarOverflowPanel.cs`

## See also

- [Menu](menu.md)
- [StatusBar](status-bar.md)
- [Ribbon](ribbon.md)
