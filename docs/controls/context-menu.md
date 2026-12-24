# ContextMenu

[Docs](../README.md) > [Controls](README.md) > ContextMenu

**In one line:** a `ContextMenu` opens on right-click and offers actions for the thing under the pointer.

## Add a right-click menu

Give the element a name in XAML:

```xml
<TextBlock x:Name="NameText" Text="Right-click me" />
```

Then create the menu in C#:

```csharp
using System.Windows.Controls;

var rename = new MenuItem { Header = "Rename" };
rename.Click += OnRename;

var delete = new MenuItem { Header = "Delete" };
delete.Click += OnDelete;

var menu = new ContextMenu();
menu.Items.Add(rename);
menu.Items.Add(delete);
NameText.ContextMenu = menu;
```

> [!IMPORTANT]
> **Limit: create context menus in C#.** The portable XAML compiler does not accept `ContextMenu` or `ContextMenuService` yet.

The entries are [menu items](menu.md), so commands, icons, check items and submenus all work.

> [!TIP]
> For application actions, **bind each item to a command** rather than handling `Click`.

The user can also press Shift+F10, or the Menu key on the keyboard.

## Use your data in the menu

A context menu takes the data context of the element it belongs to. So its items can bind to the same data.

```csharp
using System.Windows.Data;

var email = new MenuItem { Header = "Email" };
email.SetBinding(MenuItem.CommandProperty, new Binding("EmailCommand"));
menu.Items.Add(email);
```

See [commands](../fundamentals/commands.md).

## Find what was clicked

`PlacementTarget` is the element the menu opened on.

```csharp
private void OnDelete(object sender, RoutedEventArgs e)
{
    if (sender is MenuItem { Parent: ContextMenu { PlacementTarget: FrameworkElement target } }
        && target.DataContext is Pupil pupil)
    {
        _viewModel.Pupils.Remove(pupil);
    }
}
```

## Stop or change the menu before it opens

The element raises `ContextMenuOpening` first. Set `e.Handled = true` to stop the menu.

```csharp
NameText.ContextMenuOpening += OnContextMenuOpening;

private void OnContextMenuOpening(object sender, ContextMenuEventArgs e)
{
    if (!_viewModel.CanEdit)
    {
        e.Handled = true;
    }
}
```

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    request(["1. Right-click, Shift+F10 or the Menu key"]):::neutral
    opening(["2. ContextMenuOpening is raised"]):::neutral
    handled{"Did a handler set<br/>e.Handled?"}:::neutral
    stopped(["No menu"]):::neutral
    open(["3. The menu opens and raises Opened"]):::view
    closed(["4. The user closes it: Closed is raised"]):::neutral
    closing(["5. ContextMenuClosing is raised"]):::neutral
    request --> opening --> handled
    handled -->|"yes"| stopped
    handled -->|"no"| open
    open --> closed --> closing
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

## Open it from code

```csharp
menu.PlacementTarget = OptionsButton;
menu.IsOpen = true;
```

## Choose where it appears

`Placement` sets the position, for example `Bottom` or `Mouse`. `HorizontalOffset` and `VerticalOffset` move it. `ContextMenuService` sets the same options on the element instead of on the menu:

```csharp
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

ContextMenuService.SetPlacement(OptionsButton, PlacementMode.Bottom);
ContextMenuService.SetShowOnDisabled(OptionsButton, true);
```

`SetShowOnDisabled` lets the menu open on a disabled element.

> [!WARNING]
> **Watch out: position on Wayland.** On Linux with [Wayland](../platform/linux.md), the compositor decides where popups go. The menu can appear in a slightly different place.

## Most used members

| Member | What it does |
| --- | --- |
| `IsOpen` | Opens or closes the menu. |
| `PlacementTarget` | The element the menu is for. |
| `Placement` | Where it appears. |
| `StaysOpen` | Sets the popup to stay open. An outside click still closes the menu. |
| `Opened`, `Closed` | Raised when it shows or hides. |
| `ContextMenuService.IsEnabled` | Turns the menu off for an element. |

## Observe it reactively

This example stops the menu from opening while editing is not allowed.

```csharp
using System.Windows;
using ReactiveUI.Primitives;

private readonly IDisposable _opening;

public MainWindow()
{
    InitializeComponent();
    _opening = NameText.ObserveContextMenuOpening()
        .Subscribe(e => e.Handled = !_viewModel.CanEdit);
}

protected override void OnClosed(EventArgs e)
{
    _opening.Dispose();
    base.OnClosed(e);
}
```

On the menu itself, use `ObserveOpened()`, `ObserveClosed()` and `ObserveIsOpen()`. These need `using System.Windows.Controls;`.

## Go deeper

`ContextMenu` derives from `MenuBase`, which is an [items control](items-control.md). See the [`ContextMenu` and `ContextMenuService`](../reference/system-windows-controls.md#menus-tool-bars-and-hints) reference rows.

### How it works

1. Right button up, Shift+F10 or the Menu key raises `ContextMenuOpening` on the element under the input.
2. The event bubbles. The first element with an enabled menu becomes the target.
3. If nobody set `Handled`, the menu copies its placement settings and opens in a popup.
4. It enters menu mode, which captures the mouse.
5. `Opened` is raised.

On close, `Closed` is raised, then `ContextMenuClosing` on the target. Focus goes back to where it was.

A menu that you open with `IsOpen` raises neither `ContextMenuOpening` nor `ContextMenuClosing`. A child that handles `MouseRightButtonUp` also stops the menu.

#### Which setting wins

For placement settings, a value set directly on the menu wins. If it is not set, the menu takes the `ContextMenuService` value from the target element. A style value on the menu is not used then.

> [!WARNING]
> **Watch out: opening from code.** A menu opened with `IsOpen` does not take the data context of `PlacementTarget`. Set `DataContext` on the menu if items bind to data.

A keyboard request replaces `Mouse` and `MousePoint` placement with `Bottom`.

#### Keyboard and automation

| Key | Effect |
| --- | --- |
| Up, Down | Moves between items. Separators, hidden and disabled items are skipped. |
| Escape | Closes an open submenu, then the menu. |
| Menu key | Closes an open menu. |
| Alt, F10 | Closes the menu. |

The menu is its own access key scope. `ContextMenuAutomationPeer` exposes it to UI Automation.

### Every option

| Property | Type | Default |
| --- | --- | --- |
| `Placement` | `PlacementMode` | `MousePoint` |
| `HorizontalOffset`, `VerticalOffset` | `double` | `0` |
| `PlacementRectangle` | `Rect` | `Rect.Empty` |
| `CustomPopupPlacementCallback` | delegate | `null` |
| `HasDropShadow` | `bool` | Set by the theme |
| `ContextMenuService.IsEnabled` | `bool` | `true` |
| `ContextMenuService.ShowOnDisabled` | `bool` | `false` |

`ContextMenuService.SetHasDropShadow` on the element has no effect. Set `HasDropShadow` on the menu.

### Exceptions and edge cases

| Case | Result |
| --- | --- |
| `null` element in a `ContextMenuService` method | `ArgumentNullException` |
| Add a `ContextMenuOpening` handler to an object that takes no input | `ArgumentException` |
| Menu on a disabled element | It does not open, unless `ShowOnDisabled` is `true`. |
| Open a menu that is already open for another element | It closes, then opens for the new one. |

### Extend or replace it

#### Template

The Aero2 style draws a shadow around a border and a scroll viewer. It has no required template parts.

### Differences from WPF

- A click outside closes the menu even when `StaysOpen` is `true`.
- `ContextMenuService.HasDropShadow` does not reach the menu.

### Source

- `src/RPF.PresentationFramework/Controls/ContextMenu.cs`
- `src/RPF.PresentationFramework/ContextMenuService.Events.cs`
- `src/RPF.PresentationFramework/MenuBase.MenuMode.cs`
- `src/RPF.PresentationFramework.Aero2/Themes/Aero2/MenuStyles.cs`

## See also

- [Menu](menu.md)
- [Commands](../fundamentals/commands.md)
