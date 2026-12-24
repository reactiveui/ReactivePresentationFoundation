# Window

[Docs](../README.md) > [Controls](README.md) > Window

**In one line:** Use the `Window` class to show, size and close your app's windows and dialogs.

Every desktop app starts with at least one window.

## Create a first window

```xml
<Window x:Class="MyApp.MainWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        Title="Notes" Width="640" Height="400">
    <TextBox AcceptsReturn="True" />
</Window>
```

To open the window in the middle of the screen, set this in the constructor.

> [!IMPORTANT]
> **Limit: set these in C#.** The portable XAML compiler does not accept `WindowStartupLocation`, `SizeToContent`, `ResizeMode`, `WindowStyle` or `AllowsTransparency` yet.

> [!WARNING]
> **Watch out: position on Linux.** On Linux (Wayland), the desktop chooses where a window goes. `Left`, `Top` and `WindowStartupLocation` cannot move it.

```csharp
public MainWindow()
{
    InitializeComponent();
    WindowStartupLocation = WindowStartupLocation.CenterScreen;
}
```

A window holds one child. Put a panel inside it to hold several.

## Open a second window

```csharp
var details = new DetailsWindow { Owner = this };
details.Show();
```

`Show()` returns at once. Both windows stay usable. `Owner` keeps the second window with the first.

> [!WARNING]
> **Watch out: show the owner first.** Setting `Owner` to a window that is not yet on screen throws `InvalidOperationException`.

## Ask a question and wait for the answer

`ShowDialog()` opens a modal window. A modal window is one that blocks its owner until it closes.

> [!IMPORTANT]
> **Limit: the owner stays clickable.** On the `Portable` backend, `ShowDialog` waits for the dialog but does not block other windows.

```csharp
var rename = new RenameWindow { Owner = this };
if (rename.ShowDialog() == true)
{
    title.Text = rename.NewName;
}
```

Inside the dialog, set `DialogResult` to close it with an answer.

```csharp
private void OnOk(object sender, RoutedEventArgs e) => DialogResult = true;
```

> [!WARNING]
> **Watch out: `DialogResult` needs `ShowDialog()`.** Setting it on a window opened with `Show()` throws `InvalidOperationException`.

Set `IsDefault` on the OK button and `IsCancel` on the cancel button, in C#. Enter then presses OK, and Escape closes the dialog.

```csharp
okButton.IsDefault = true;
cancelButton.IsCancel = true;
```

## Ask before closing

`Closing` lets you stop the close.

```csharp
protected override void OnClosing(CancelEventArgs e)
{
    base.OnClosing(e);
    e.Cancel = hasUnsavedChanges
        && MessageBox.Show(this, "Discard your changes?", "Notes", MessageBoxButton.YesNo) == MessageBoxResult.No;
}
```

> [!IMPORTANT]
> **Limit: the title bar close button cannot be stopped.** On the `Portable` backend, `Closing` runs, but `e.Cancel` is ignored. It works for `Close()` calls.

`Closed` is raised after the window is gone. Use it to dispose subscriptions.

> [!WARNING]
> **Watch out: a closed window stays closed.** Calling `Show()` on it throws `InvalidOperationException`. Create a new window instead.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
stateDiagram-v2
    direction LR
    [*] --> Created
    Created --> Open : Show(), Loaded
    Open --> Open : Activate()
    Open --> Closing : Close()
    Closing --> Open : e.Cancel = true
    Closing --> Closed : Closed
    Closed --> [*]
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    class Created, Open, Closing, Closed view
```

## Fit the window to its content

```csharp
SizeToContent = SizeToContent.WidthAndHeight;
ResizeMode = ResizeMode.NoResize;
```

## Look up the members you use most

| Member | What it does |
| --- | --- |
| `Title`, `Icon` | Title bar text and picture. |
| `Width`, `Height`, `MinWidth`, `MinHeight` | Size and limits. |
| `Left`, `Top` | Position on the screen. |
| `WindowStartupLocation` | `Manual`, `CenterScreen` or `CenterOwner`. |
| `WindowState` | `Normal`, `Minimized` or `Maximized`. |
| `ResizeMode` | Whether the user can resize or minimize. |
| `WindowStyle` | The kind of frame. |
| `SizeToContent` | Sizes the window from its content. |
| `Topmost` | Keeps the window above others. |
| `ShowInTaskbar` | Shows the window in the taskbar. |
| `Owner`, `DialogResult` | Used for dialogs. |
| `Loaded`, `Activated`, `Closing`, `Closed` | Life cycle events. |

The application decides when it exits, for example when the last window closes. See [application and window lifetime](../fundamentals/README.md).

## Observe it reactively

This example shows the window state in a text block.

```csharp
using ReactiveUI.Primitives;

public partial class MainWindow : Window
{
    private readonly IDisposable stateSubscription;

    public MainWindow()
    {
        InitializeComponent();
        stateSubscription = this.ObserveWindowState().Subscribe(ShowState);
    }

    protected override void OnClosed(EventArgs e)
    {
        stateSubscription.Dispose();
        base.OnClosed(e);
    }

    private void ShowState(WindowState state) => statusText.Text = state.ToString();
}
```

Events work the same way, for example `ObserveClosing()` and `ObserveActivated()`. See [the reactive guide](../reactive/README.md).

## Draw your own title bar

```csharp
WindowStyle = WindowStyle.None;
AllowsTransparency = true;
ResizeMode = ResizeMode.CanResizeWithGrip;
```

> [!NOTE]
> `AllowsTransparency` needs `WindowStyle.None`. **Set both before the window is shown.**

Call `DragMove()` from a mouse press to let the user move the window.

```csharp
private void OnTitleBarPressed(object sender, MouseButtonEventArgs e) => DragMove();
```

You can also use `WindowChrome`, which adds caption and resize areas to a window you draw yourself. On Windows, it is the usual WPF way, because `AllowsTransparency` draws more slowly.

> [!TIP]
> Use `AllowsTransparency` only when the window needs **see-through areas**.

## Go deeper

The type is [`Window`](../reference/system-windows-framework.md).

### How it works

The first `Show()` runs in this order:

1. `Visibility` becomes `Visible`.
2. RPF creates the native window and adds the window to `Application.Windows`. The first one becomes `MainWindow`.
3. `SourceInitialized` runs. With a host that cannot prepare hidden windows, it runs after step 5.
4. The elements initialize, and layout runs once.
5. The native window appears, and its state and position are applied.
6. `Loaded` runs.
7. `ContentRendered` runs. It can run before the first frame is on screen.

`Close()` runs in this order:

1. `Closing` runs. Set `e.Cancel` to stop here.
2. Owned windows close. They get `Closed` but no `Closing`.
3. Hosted browsers are disposed and the native window is destroyed.
4. `Closed` runs.
5. `Application` removes the window and applies `ShutdownMode`.

`Unloaded` is queued, so it can run after `Closed`. A title bar close and `Application.Shutdown` force the close. `Closing` runs, but `e.Cancel` is ignored. If the dispatcher shuts down while a window is open, `Closing` and `Closed` do not run.

`ShowDialog()` calls `Show()` and then runs a nested message loop. The loop stops when the window raises `Closed`.

`IsActive`, `Activated` and `Deactivated` change only when your code calls `Activate()` or `Hide()`. Switching windows on the desktop does not change them on the `Portable` backend.

### Every option

| Property | Type | Default |
| --- | --- | --- |
| `Title` | `string` | empty |
| `Width`, `Height` | `double` | `800` and `600` |
| `Left`, `Top` | `double` | `NaN` |
| `WindowStartupLocation` | plain property | `Manual` |
| `WindowState` | `WindowState` | `Normal` |
| `WindowStyle` | `WindowStyle` | `SingleBorderWindow` |
| `ResizeMode` | `ResizeMode` | `CanResize` |
| `SizeToContent` | `SizeToContent` | `Manual` |
| `Topmost`, `AllowsTransparency` | `bool` | `false` |
| `ShowInTaskbar`, `ShowActivated` | `bool` | `true` |
| `RestoreBounds` | `Rect`, read-only | `Rect.Empty` before `Show` |

| Member | Effect |
| --- | --- |
| `Hide()` | Hides the window. `Show()` brings it back. |
| `Activate()` | Returns `false` if the window is not shown and visible. |
| `OwnedWindows` | The windows that close with this one. |
| `Window.GetWindow(element)` | Finds the window of an element, or `null`. |
| `SourceInitialized`, `LocationChanged`, `StateChanged`, `DpiChanged` | Native window notifications. |

`Width` and `Height` are set in the constructor as local values. A `Style` setter for them therefore has no effect.

With `SizeToContent`, RPF measures the content with no limit in that direction. It then keeps the result between the minimum and maximum size. A resize by the user, or maximizing, sets `SizeToContent` back to `Manual`.

`CenterScreen` uses the work area of the owner's screen. Without an owner, it uses the screen under the pointer. `CenterOwner` keeps the window inside that work area.

A window is a focus scope. Tab, Ctrl+Tab and arrow keys cycle inside it.

### Exceptions and edge cases

| Case | What happens |
| --- | --- |
| `Show` or `ShowDialog` after `Close` | `InvalidOperationException` |
| `ShowDialog` on a visible window | `InvalidOperationException` |
| `DialogResult` without `ShowDialog` | `InvalidOperationException` |
| `Owner` is closed or not yet shown | `InvalidOperationException` |
| `Owner` would make a loop | `ArgumentException` |
| `AllowsTransparency` with another `WindowStyle` | `InvalidOperationException` at `Show` |
| `AllowsTransparency` set after `Show` | `InvalidOperationException` |
| `Maximized` with `ShowActivated` set to `false` | `InvalidOperationException` |
| An undefined `WindowStartupLocation` | `InvalidEnumArgumentException` |
| `Close` while a browser dialog handler runs | `InvalidOperationException` |
| `Close` a second time, or inside `Closing` | Nothing happens. |
| `Hide` on a dialog | `ShowDialog` keeps waiting. |
| A dialog closed without a result | `ShowDialog` returns `null`. |
| `DragMove` with no pointer press | Nothing happens. |
| A state set before `Show` | No `StateChanged`. |

> [!WARNING]
> **Watch out: a canceled close keeps `DialogResult`.** Setting the same value again does nothing. Set `DialogResult` to `null` first.

### Threading

Call every member on the window's UI thread. A call from another thread throws `InvalidOperationException`.

### Differences from WPF

These apply to the `Portable` backend. On Linux, it uses [Wayland](../platform/linux.md).

- `Width` and `Height` set the size of the content area, not the outer window.
- On Linux desktops without server-side title bars, such as GNOME, a window has no title bar.
- On Linux (Wayland), `ShowInTaskbar` has no effect.
- `ToolWindow` and `ThreeDBorderWindow` styles look like ordinary windows on Linux and macOS.
- `CenterOwner` works only when the owner is a `Window`, not a raw window handle.
- With monitors of different scales, placing a window on another monitor is approximate.
- `GlassFrameThickness`, `NonClientFrameEdges` and `UseAeroCaptionButtons` of `WindowChrome` apply on Windows only.
- The system menu has no Move or Size entries.
- On Linux, `Icon` needs a compositor that supports window icons (`xdg-toplevel-icon`). Without it, nothing changes and no error appears.
- On macOS, `Icon` changes the Dock icon for the whole app. macOS windows have no icon of their own.

### Source

- `src/RPF.PresentationFramework/Window.cs`
- `src/RPF.PresentationFramework/Window.Parity.cs`
- `src/RPF.PresentationFramework/Window.Placement.cs`
- `src/RPF.PresentationFramework/Window.WindowState.cs`
- `src/RPF.Platform/PlatformWpfWindow.cs`

## See also

- [Windows](../fundamentals/windows.md)
- [MessageBox](message-box.md)
- [Popup](popup.md)
- [Platform notes](../platform/README.md)
