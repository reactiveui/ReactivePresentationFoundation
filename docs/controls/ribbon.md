# Ribbon

[Docs](../README.md) > [Controls](README.md) > Ribbon

**In one line:** a ribbon is a tabbed tool bar, like the one in many office programs.

The controls live in the `System.Windows.Controls.Ribbon` namespace, in a separate package.

The ribbon suits an app with very many commands, such as an office program. Few new apps use one. RPF supports it because WPF has it. For most apps, use a [Menu](menu.md) with a [ToolBar](tool-bar.md).

## Add the package

The `ReactiveUI.RPF.Sdk` project SDK does not include the ribbon. Add the package:

```xml
<Project Sdk="ReactiveUI.RPF.Sdk/VERSION">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net11.0</TargetFramework>
    <UseWPF>true</UseWPF>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <RPFPortablePackageReference Include="RPF.Ribbon" Version="VERSION" />
  </ItemGroup>
</Project>
```

VERSION is the package version you installed. Keep all RPF packages on the same version.

`RPFPortablePackageReference` adds the package only for the `Portable` backend. The `WindowsWpf` backend uses Microsoft's WPF, which already has a ribbon. See [getting started](../getting-started/README.md).

## Make a ribbon

Map the ribbon namespace to a prefix, then use the controls:

```xml
<Window x:Class="MyApp.MainWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:ribbon="clr-namespace:System.Windows.Controls.Ribbon;assembly=System.Windows.Controls.Ribbon">
    <DockPanel>
        <ribbon:Ribbon x:Name="MainRibbon" DockPanel.Dock="Top">
            <ribbon:RibbonTab Header="Home">
                <ribbon:RibbonGroup Header="File">
                    <ribbon:RibbonButton Label="Save" Click="OnSave" />
                    <ribbon:RibbonToggleButton Label="Bold" />
                </ribbon:RibbonGroup>
            </ribbon:RibbonTab>
        </ribbon:Ribbon>
        <TextBox />
    </DockPanel>
</Window>
```

A tab holds groups, and a group holds controls. `Label` is the text under or beside a control. `SmallImageSource` and `LargeImageSource` set its pictures.

![A ribbon with an application menu button at the far left, then the Home and View tabs. The Home tab shows a File group that holds the Save and Bold buttons.](../images/controls/ribbon-parts.jpg)

## Choose a control

| Control | What it does |
| --- | --- |
| `RibbonButton` | A button. |
| `RibbonToggleButton` | A button that stays pressed. |
| `RibbonCheckBox`, `RibbonRadioButton` | Check and pick-one controls. |
| `RibbonMenuButton`, `RibbonSplitButton` | A button with a drop-down. |
| `RibbonComboBox`, `RibbonGallery` | Lists of choices. |
| `RibbonTextBox` | Typing in the ribbon. |
| `RibbonSeparator` | A divider. |
| `RibbonControlGroup` | Keeps small controls together. |
| `RibbonToolTip` | A larger pop-up hint. |

The ribbon also has these parts:

- `RibbonApplicationMenu`: the menu at the far left.
- `RibbonQuickAccessToolBar`: a few buttons that are always visible.
- `RibbonContextualTabGroup`: tabs that show only for some tasks.

## Show a drop-down gallery

A gallery is a list of choices shown in categories.

```xml
<ribbon:RibbonMenuButton Label="Color">
    <ribbon:RibbonGallery>
        <ribbon:RibbonGalleryCategory Header="Basic">
            <ribbon:RibbonGalleryItem Content="Red" />
            <ribbon:RibbonGalleryItem Content="Blue" />
        </ribbon:RibbonGalleryCategory>
    </ribbon:RibbonGallery>
</ribbon:RibbonMenuButton>
```

> [!IMPORTANT]
> **Limit: drop-down position.** Drop-downs can open in another place with several monitors or mixed display scaling. [Wayland](../platform/linux.md) places popups itself.

## Run actions

Ribbon buttons take a [command](../fundamentals/commands.md). They also raise events. `RibbonButton` raises `Click`, as any [button](button.md) does.

```csharp
private void OnSave(object sender, RoutedEventArgs e) => _document.Save();
```

## Use keyboard key tips

A key tip is the letter or letters shown over a control when the user presses Alt. Typing them uses the control.

```xml
<ribbon:RibbonButton Label="Save" KeyTip="S" />
```

> [!IMPORTANT]
> **Limit: no error beep on Linux and macOS.** The key tip error beep is silent there.

## Minimize the ribbon

Set `IsMinimized` on the `Ribbon` to show only the tab headers.

## Draw the window frame

`RibbonWindow` is a `Window` that draws its own title bar, so the ribbon can use that space. Use it as the root element in XAML and as the base class of your window:

```csharp
public partial class MainWindow : System.Windows.Controls.Ribbon.RibbonWindow
{
    public MainWindow() => InitializeComponent();
}
```

```xml
<ribbon:RibbonWindow x:Class="MyApp.MainWindow"
                     xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                     xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                     xmlns:ribbon="clr-namespace:System.Windows.Controls.Ribbon;assembly=System.Windows.Controls.Ribbon">
</ribbon:RibbonWindow>
```

> [!IMPORTANT]
> **Limit: window menu on Linux and macOS.** `RibbonWindow` shows RPF's own window menu, not the system one.

## Observe it reactively

Add the `RPF.Reactive.Ribbon` package to get `ObserveX()` methods for ribbon members.

```xml
<PackageReference Include="RPF.Reactive.Ribbon" Version="VERSION" />
```

This example writes whether the ribbon is minimized.

```csharp
using System.Diagnostics;
using System.Windows.Controls.Ribbon;
using ReactiveUI.Primitives;

private readonly IDisposable _minimized;

public MainWindow()
{
    InitializeComponent();
    _minimized = MainRibbon.ObserveIsMinimized()
        .Subscribe(static minimized => Debug.WriteLine(minimized ? "Tab headers only" : "Full ribbon"));
}

protected override void OnClosed(EventArgs e)
{
    _minimized.Dispose();
    base.OnClosed(e);
}
```

Others include `ObserveCollapsed()` and, on a `RibbonMenuButton`, `ObserveDropDownOpened()`.

## Know what the package includes

The package has:

- tabs, groups, controls and galleries
- the application menu, quick access tool bar and contextual tabs
- key tips, resizing and `RibbonWindow`

Its built-in text follows the app's current UI language.

> [!IMPORTANT]
> **Limit: the look can differ from WPF.** The look on screen can differ slightly. On Linux and macOS the ribbon uses the Aero look.

## Go deeper

The [ribbon reference page](../reference/system-windows-controls-ribbon.md) lists the types.

### How it works

`Ribbon` is a [selector](selector.md). Its items are the tabs, and one tab is selected at a time.

On first load, RPF creates an empty `ApplicationMenu` and `QuickAccessToolBar` if you set none. When the window gets too narrow, a tab shrinks its groups one step at a time.

`GroupSizeReductionOrder` on a `RibbonTab` names the groups to shrink first. After that list, RPF cycles through the groups from the last one.

A window narrower than 300 or shorter than 250 sets `IsCollapsed`. That hides the ribbon. The `Collapsed` and `Expanded` events report it. Both are direct events.

### Every option

| Member | Type | Default | Effect |
| --- | --- | --- | --- |
| `IsMinimized` | `bool` | `false` | Shows tab headers only. It takes effect once the tabs are built. |
| `IsDropDownOpen` | `bool` | `false` | Shows the tab over the content. Always `false` unless minimized. |
| `IsCollapsed` | `bool` | `false` | Forced to `true` in a small window. |
| `ShowQuickAccessToolBarOnTop` | `bool` | `true` | Places the tool bar above the tabs. |
| `Title`, `TitleTemplate` | `object`, `DataTemplate` | `null` | In a `RibbonWindow`, a non-empty window title wins over `Title`. |
| `WindowIconVisibility` | `Visibility` | `Visible` | Icon of the `RibbonWindow`. |
| `HelpPaneContent` | `object` | `null` | Content beside the tabs. |
| `ContextualTabGroups`, `ContextualTabGroupsSource` | collection | empty, `null` | Use one of the two. |

### Exceptions and edge cases

| Exception | When |
| --- | --- |
| `InvalidOperationException` | You use both `ContextualTabGroups` and `ContextualTabGroupsSource`. |

Keyboard and mouse input does the following.

| Input | Effect |
| --- | --- |
| Alt or F10 | Starts key tips. Alt waits 500 ms before showing them. |
| Ctrl+Left, Ctrl+Right | Moves between the quick access tool bar, tab headers and tab. |
| Escape | Closes the drop-down or returns focus. |
| Mouse wheel over the ribbon | Selects the next or previous tab, when not minimized. |
| Double-click a tab header | Minimizes or restores the ribbon. |

### Extend or replace it

| Template part | Type |
| --- | --- |
| `PART_ContextualTabGroupItemsControl` | `RibbonContextualTabGroupItemsControl` |
| `PART_TitlePanel` | `RibbonTitlePanel` |
| `PART_TitleHost`, `PART_HelpPane` | `ContentPresenter` |
| `QatTopHost` | `Grid` |
| `PART_ITEMSPRESENTERPOPUP` | `Popup` |

UI Automation offers expand and collapse, which minimizes and restores the ribbon. A collapsed ribbon offers no patterns.

### Differences from WPF

- The error beep for a wrong key tip sounds only on Windows.
- The double-click time for type-ahead search comes from Windows. Elsewhere RPF uses a fixed value.

### Source

- `src/RPF.Ribbon/Ribbon.cs` and the other `Ribbon.*.cs` files
- `src/RPF.Ribbon/RibbonTab.Resizing.cs`
- `src/RPF.Ribbon/Controls/KeyTipService.cs`

## See also

- [ToolBar](tool-bar.md)
- [Menu](menu.md)
