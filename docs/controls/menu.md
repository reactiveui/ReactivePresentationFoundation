# Menu and MenuItem

[Docs](../README.md) > [Controls](README.md) > Menu and MenuItem

**In one line:** a `Menu` is the bar of commands, usually at the top of a window.

Each `MenuItem` is one entry, and can hold a submenu.

## Make a menu bar

```xml
<DockPanel>
    <Menu DockPanel.Dock="Top">
        <MenuItem Header="_File">
            <MenuItem Header="_New" Click="OnNew" />
            <MenuItem Header="_Open..." Click="OnOpen" />
            <Separator />
            <MenuItem Header="E_xit" Click="OnExit" />
        </MenuItem>
        <MenuItem Header="_Help" />
    </Menu>
    <TextBox />
</DockPanel>
```

```csharp
private void OnExit(object sender, RoutedEventArgs e) => Close();
```

![A menu bar with File and Help, where the open File submenu shows New, Open, a separator and Exit.](../images/controls/menu-parts.jpg)

Write `OnNew` and `OnOpen` in the same way. `Header` is the label. A `Separator` draws a line between groups. See [DockPanel](dock-panel.md).

## Use the keyboard

An underscore marks the [access key](../fundamentals/focus-and-keyboard-navigation.md). In `_File`, the letter F is the key.

Press Alt on its own, or F10, to move to the menu. Arrow keys move around it. Enter runs an item. Escape closes one level.

## Run a command

> [!TIP]
> For application actions, **bind `Command`** to your own `ICommand` instead of handling `Click`. A menu item and a button can then share one [command](../fundamentals/commands.md).

Keep `Click` for window chores, such as closing the window.

```xml
<MenuItem Header="_Copy" Command="ApplicationCommands.Copy" />
<MenuItem Header="_Save" Command="{Binding SaveCommand}" CommandParameter="draft" />
```

When a command cannot run, the item is grayed out. A built-in command also shows its shortcut keys.

`InputGestureText` sets the shortcut label yourself.

> [!WARNING]
> **Watch out: a label is not a shortcut.** `InputGestureText` only shows text. It does not make the keys work.

> [!IMPORTANT]
> **Limit: some menu settings need C#.** The portable XAML compiler does not accept `InputGestureText`, `IsMainMenu`, the `Icon` property or `ItemContainerStyle` yet.

```csharp
SaveMenuItem.InputGestureText = "Ctrl+S";
```

## Add check items

```xml
<MenuItem x:Name="ToolbarMenuItem" Header="Show _toolbar" IsCheckable="True" IsChecked="True" />
```

A checkable item flips `IsChecked` on each click and raises `Checked` or `Unchecked`. There is no built-in radio group. Clear the other items yourself in a handler.

Set `StaysOpenOnClick="True"` to keep the menu open after a click.

## Add an icon

```csharp
using System.Windows.Controls;

PrintMenuItem.Icon = new TextBlock { Text = "P" };
```

`PrintMenuItem` is a `MenuItem` with `x:Name="PrintMenuItem"`.

## Build a menu from data

```csharp
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

var style = new Style(typeof(MenuItem));
style.Setters.Add(new Setter(HeaderedItemsControl.HeaderProperty, new Binding("Title")));
style.Setters.Add(new Setter(MenuItem.CommandProperty, new Binding("Command")));
style.Setters.Add(new Setter(ItemsControl.ItemsSourceProperty, new Binding("Children")));

MainMenu.ItemContainerStyle = style;
MainMenu.ItemsSource = commands;
```

The style applies to each [item container](items-control.md), which here is a `MenuItem`.

## Most used members

| Member | What it does |
| --- | --- |
| `MenuItem.Header` | The label. |
| `MenuItem.Click` | Raised when the item is chosen. |
| `MenuItem.Command`, `CommandParameter` | The action to run. |
| `MenuItem.IsCheckable`, `IsChecked` | Check items. |
| `MenuItem.Icon` | A small picture or symbol. |
| `MenuItem.InputGestureText` | Shortcut label. |
| `MenuItem.IsSubmenuOpen` | Whether its submenu is showing. |
| `MenuItem.SubmenuOpened`, `SubmenuClosed` | Raised when a submenu changes. |
| `Menu.IsMainMenu` | `true` (default) lets Alt and F10 reach this menu. |

## Observe it reactively

This example shows or hides the toolbar when the check item changes.

```csharp
using System.Windows;
using System.Windows.Controls;
using ReactiveUI.Primitives;

private readonly IDisposable _toolbar;

public MainWindow()
{
    InitializeComponent();
    _toolbar = ToolbarMenuItem.ObserveIsChecked()
        .Subscribe(isChecked => MainToolBar.Visibility = isChecked ? Visibility.Visible : Visibility.Collapsed);
}

protected override void OnClosed(EventArgs e)
{
    _toolbar.Dispose();
    base.OnClosed(e);
}
```

Also useful: `ObserveClick()`, `ObserveSubmenuOpened()` and `ObserveIsSubmenuOpen()`.

## Fill a submenu when it opens

```xml
<MenuItem x:Name="RecentMenu" Header="_Recent" SubmenuOpened="OnRecentOpened">
    <MenuItem Header="Loading..." />
</MenuItem>
```

```csharp
private void OnRecentOpened(object sender, RoutedEventArgs e)
{
    RecentMenu.Items.Clear();
    foreach (var file in _recentFiles)
    {
        RecentMenu.Items.Add(new MenuItem { Header = file });
    }
}
```

> [!WARNING]
> **Watch out: empty submenu.** A submenu with no items cannot open, so the XAML holds one placeholder item.

`SubmenuOpened` is a routed event. Check `e.OriginalSource` if the submenu has submenus of its own.

> [!IMPORTANT]
> **Limit: submenu position on Wayland.** The [compositor](../platform/linux.md) decides where popups go. A submenu can appear in a slightly different place.

## Go deeper

Type rows: [`Menu` and `MenuItem`](../reference/system-windows-controls.md#menus-tool-bars-and-hints).

### How it works

`Menu` arranges its items in a `WrapPanel`. Each `MenuItem` picks its template from its `Role`: `TopLevelHeader`, `TopLevelItem`, `SubmenuHeader` or `SubmenuItem`. An item with children is a header, unless it is checkable.

A submenu opens in a popup. A custom template supplies its own with a `Popup` named `PART_Popup`. The Aero2 templates highlight the current item with triggers and use no visual states.

A choice on an item with no children runs in this order:

1. A checkable item flips `IsChecked`, which raises `Checked` or `Unchecked`.
2. `Click` fires.
3. `Command` runs.
4. The menu closes, unless `StaysOpenOnClick` is `true`.

`SubmenuOpened` fires when the popup opens, and `SubmenuClosed` when it closes. All five events are bubbling routed events.

Pressing Alt and releasing it, or pressing F10, moves focus to the first item of a main menu in that window.

| Key | On the menu bar | In a submenu |
| --- | --- | --- |
| Left, Right | Move to another item | Close this level, open a child |
| Up, Down | Down opens the submenu | Move to another item |
| Enter, Space | Choose or open | Choose or open |
| Escape | Leave the menu | Close one level |
| Home | First item | First item |

Once focus is in the menu, an access key works without Alt.

### Every option

| Member | Type | Default | Effect |
| --- | --- | --- | --- |
| `Menu.IsMainMenu` | `bool` | `true` | Alt and F10 reach this menu. |
| `MenuItem.IsCheckable` | `bool` | `false` | A click toggles the check. |
| `MenuItem.IsChecked` | `bool` | `false` | Binds two-way by default. |
| `MenuItem.IsSubmenuOpen` | `bool` | `false` | Binds two-way by default. |
| `MenuItem.StaysOpenOnClick` | `bool` | `false` | Keeps the menu open. |
| `MenuItem.InputGestureText` | `string` | Empty | Filled from a `RoutedCommand` key gesture if you do not set it. |
| `MenuItem.Icon` | `object` | `null` | Content of the icon column. |
| `MenuItem.CommandTarget` | `IInputElement` | `null` | The item itself is used when `null`. |
| `MenuItem.Role` | `MenuItemRole` | `TopLevelItem` | Read-only. |
| `MenuItem.IsHighlighted`, `IsPressed` | `bool` | `false` | Read-only states. |
| `UsesItemContainerTemplate`, `ItemContainerTemplateSelector` | | | Creates containers from templates. |

The `MenuItem.SeparatorStyleKey` style applies to a `Separator` inside a menu item. `ItemContainerStyle` skips separators.

### Exceptions and edge cases

| Case | Result |
| --- | --- |
| One `MenuItem` placed in two menus | `InvalidOperationException`. |
| A `MenuItem` placed inside itself | `InvalidOperationException`. |
| `CanExecute` returns `false` | The item is disabled. |
| The last child of an open submenu is removed | The submenu closes. |
| An item is unloaded or disabled | Its submenu closes. |

`CanExecuteChanged` can come from a background thread. The item moves the update to the UI thread.

The automation peer reports `MenuItem`. Headers support expand and collapse, checkable items support toggle, and leaf items support invoke.

### Differences from WPF

- Pointing at a submenu header inside a submenu does not open it after a delay. Click it, or press Right. It opens on pointing only when another submenu at that level is already open.
- Left and Right in a drop-down do not move to the next menu on the bar. Left closes the drop-down, then press Left or Right again.

### Source

- `src/RPF.PresentationFramework/MenuItem.cs`
- `src/RPF.PresentationFramework/MenuNavigation.cs`
- `src/RPF.PresentationFramework/MenuModeKeyboard.cs`
- `src/RPF.PresentationFramework/MenuBase.cs`
- `src/RPF.PresentationFramework.Aero2/Themes/Aero2/MenuItemStyles.cs`

## See also

- [ContextMenu](context-menu.md)
- [ToolBar](tool-bar.md)
- [Commands](../fundamentals/commands.md)
