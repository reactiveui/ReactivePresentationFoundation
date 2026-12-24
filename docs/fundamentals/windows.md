# Windows

[Docs](../README.md) > [Fundamentals](README.md) > Windows

**In one line:** a window is one top-level frame on the screen, with a title bar and your content.

This page covers how a window opens, closes and keeps its size. The [Window control page](../controls/window.md) lists its members.

## Open a window

Create the window and call `Show`. `Show` returns at once, and both windows stay usable.

```csharp
var settings = new SettingsWindow();
settings.Show();
```

## Open a dialog

A dialog is a window the user must answer before the app carries on. Call `ShowDialog` for one. The call does not return until the dialog closes. It returns a `bool?` that says how the user closed it.

```csharp
var dialog = new RenameWindow { Owner = this };
if (dialog.ShowDialog() == true)
{
    Title = dialog.NewName;
}
```

`NewName` is a property that you add to `RenameWindow`.

> [!IMPORTANT]
> **Limit: other windows stay usable on `Portable`.** `ShowDialog` waits for the dialog to close, but it does not disable your other windows.

The `Owner` is the window that a dialog or tool window belongs to. An owned window stays above its owner and closes with it.

Inside the dialog, set `DialogResult` to close it and give the answer:

```csharp
public partial class RenameWindow : Window
{
    public RenameWindow()
    {
        InitializeComponent();
        OkButton.IsDefault = true;
        CancelButton.IsCancel = true;
    }

    public string NewName => NameBox.Text;

    private void OnOk(object sender, RoutedEventArgs e) => DialogResult = true;
}
```

`IsDefault` makes Enter press the button. `IsCancel` makes Escape press it and close the dialog.

> [!TIP]
> **Use `MessageBox.Show` for yes or no.** See [`MessageBox.Show`](../controls/message-box.md). You do not need your own window.

## Follow the lifetime of a window

A window raises these events as it lives. `Activated` can happen many times.

| Event | When it happens |
| --- | --- |
| `Loaded` | The content is ready and laid out. |
| `ContentRendered` | The content has been drawn for the first time. |
| `Activated` | The window becomes the one the user is working in. |
| `Closing` | Someone asked the window to close. You can still stop it. |
| `Closed` | The window has closed. |

> [!IMPORTANT]
> **Limit: `Activated` does not follow mouse clicks on `Portable`.** `IsActive`, `Activated` and `Deactivated` change only when you call `Activate` or `Hide`.

> [!WARNING]
> **Watch out: a closed window stays closed.** You cannot show it again. To put a window away and bring it back, call `Hide` and then `Show`.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
stateDiagram-v2
    state Open {
        state "Shown" as Shown
        state "Hidden" as Hidden
        [*] --> Shown
        Shown --> Hidden: Hide
        Hidden --> Shown: Show
    }
    [*] --> Created
    Created --> Open: Show
    Open --> Closing: Close
    Closing --> Open: Cancel = true
    Closing --> Closed
    Closed --> [*]
```

## Stop a window from closing

Set `Cancel` in the `Closing` event.

```csharp
public MainWindow()
{
    InitializeComponent();
    Closing += OnClosing;
}

private void OnClosing(object? sender, CancelEventArgs e)
{
    if (HasUnsavedChanges)
    {
        e.Cancel = true;
    }
}
```

`CancelEventArgs` is in `System.ComponentModel`. `HasUnsavedChanges` is your own property.

> [!WARNING]
> **Watch out: `Cancel` may not stop shutdown.** The app can force windows to close during shutdown. Save important data in `Closing`.

See [the application](application.md).

## Set the size and position

Set `Width` and `Height` in XAML or C#. Position and start-up behavior go in C#.

> [!IMPORTANT]
> **Limit: you cannot place a window on Linux.** [Wayland](../platform/linux.md) chooses where a window goes. `Left`, `Top` and `WindowStartupLocation` cannot place it.

```csharp
var window = new MainWindow
{
    Width = 800,
    Height = 600,
    MinWidth = 400,
    WindowStartupLocation = WindowStartupLocation.CenterScreen,
};
window.Show();
```

| Property | What it does |
| --- | --- |
| `Width`, `Height` | Size of the window. |
| `MinWidth`, `MaxWidth`, `MinHeight`, `MaxHeight` | Limits on resizing. |
| `Left`, `Top` | Position on the screen. |
| `WindowStartupLocation` | `Manual`, `CenterScreen` or `CenterOwner`. |
| `SizeToContent` | Size the window to fit what is inside it. |
| `WindowState` | `Normal`, `Minimized` or `Maximized`. |
| `ResizeMode` | Whether the user can resize it. |
| `WindowStyle` | The kind of border and title bar. |
| `Topmost` | Keep the window above others. |

## Watch a window reactively

This example shows the window state in the title.

```csharp
using ReactiveUI.Primitives;

private IDisposable? _state;

public MainWindow()
{
    InitializeComponent();
    _state = this.ObserveWindowState()
        .Subscribe(state => Title = $"Window is {state}");
    Closed += (_, _) => _state?.Dispose();
}
```

Events have methods too, such as `ObserveClosing`, `ObserveClosed` and `ObserveActivated`.

## Limits

These limits apply to the `Portable` backend.

- On Linux, `ShowInTaskbar` has no effect.
- On Linux desktops that do not draw title bars for apps, such as GNOME, a window has no title bar.
- Sizing across window states and changes of screen scale does not yet match WPF in every case.
- `HwndSource` and `WindowInteropHelper` work with [window handles](../platform/interop.md). They are for Windows only.

## Go deeper

[`Window` and `WindowState`](../reference/system-windows-framework.md) are listed in the reference.

### How it works

`Show` does this work before it returns:

1. It asks the presentation host for a native window.
2. It runs the first layout.
3. It shows the native window and raises `SourceInitialized`.
4. It raises `Loaded`, then `ContentRendered`.

Some hosts create the native window early. Then `SourceInitialized` comes before the first layout.

`ShowDialog` calls `Show` and then runs a nested dispatcher frame until `Closed`. Setting `DialogResult` to a new value calls `Close`. A button with `IsCancel` sets it to `false`.

`Close` raises `Closing`. It then closes owned windows without their `Closing` event. It releases the native window and raises `Closed`.

A forced close, as at application shutdown, raises `Closing` and ignores `Cancel`. When the dispatcher itself shuts down, neither `Closing` nor `Closed` is raised.

### Every option

| Member | Type | Default | Effect |
| --- | --- | --- | --- |
| `Title` | `string` | Empty | Title bar text. |
| `Width`, `Height` | `double` | `800`, `600` | Set as local values by the constructor. |
| `Left`, `Top` | `double` | `NaN` | Position. |
| `WindowState` | `WindowState` | `Normal` | Size state on screen. |
| `WindowStyle` | `WindowStyle` | `SingleBorderWindow` | Border and title bar. |
| `ResizeMode` | `ResizeMode` | `CanResize` | How the user can resize. |
| `SizeToContent` | `SizeToContent` | `Manual` | Sizes to the content. |
| `Topmost`, `ShowInTaskbar`, `ShowActivated` | `bool` | `false`, `true`, `true` | Stacking, taskbar and focus. |
| `AllowsTransparency` | `bool` | `false` | Needs `WindowStyle.None`. |
| `Icon`, `TaskbarItemInfo` | | `null` | Window icon and taskbar state. |
| `OwnedWindows`, `RestoreBounds`, `IsActive` | | | Read only. |
| `Window.GetWindow` | static method | | Finds the window that holds an element. |
| `DragMove`, `Hide`, `Activate` | methods | | Move, hide or mark as active. |
| `SourceInitialized`, `Deactivated`, `LocationChanged`, `StateChanged`, `DpiChanged` | events | | Other lifetime and placement changes. |

Because the size is a local value, a style cannot set a window's `Width` or `Height`.

### Exceptions and edge cases

| Exception or result | When |
| --- | --- |
| `InvalidOperationException` | You show a closed window, or call `ShowDialog` on a visible one. |
| `InvalidOperationException` | You set `DialogResult` on a window that was not opened with `ShowDialog`. |
| `InvalidOperationException` | The `Owner` was never shown, or either window is closed. |
| `ArgumentException` | The owner chain would loop. |
| `InvalidOperationException` | `AllowsTransparency` changes after `Show`, or is `true` with another `WindowStyle`. |
| `InvalidOperationException` | `ShowActivated` is `false` and `WindowState` is `Maximized`. |
| `InvalidOperationException` | No presentation host is registered. |
| `false` | `Activate` on a window that is not shown. |

If `Closing` cancels a dialog, `DialogResult` keeps the value. Setting the same value again does not close the window.

### Threading

Create, show and close a window on its own thread. On macOS that must be the process main thread.

### Extend or replace it

Override `OnSourceInitialized`, `OnClosing`, `OnClosed`, `OnContentRendered`, `OnActivated` or `OnStateChanged`. A [template](templates.md) or a `WindowChrome` changes the frame.

### Differences from WPF

- `Width` and `Height` start at `800` and `600`.
- `ContentRendered` follows `Loaded` inside `Show`. It does not wait for a frame on screen.
- `ShowDialog` does not disable other windows.
- Native focus changes do not update `IsActive`.

### Source

- `src/RPF.PresentationFramework/Window.cs`
- `src/RPF.PresentationFramework/Window.Parity.cs`
- `src/RPF.PresentationFramework/Window.Placement.cs`
- `src/RPF.Platform/PlatformWpfWindow.cs`

## See also

- [The application](application.md)
- [Window control](../controls/window.md)
- [Focus and keyboard navigation](focus-and-keyboard-navigation.md)
- [Platforms](../platform/README.md)
