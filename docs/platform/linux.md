# Linux

[Docs](../README.md) > [Platforms](README.md) > Linux

**In one line:** your RPF app runs on Linux in a Wayland session, using the `Portable` backend.

## Run an app on Linux

You do not need a separate Linux project. This one works as it is, once you replace `VERSION` with the package version you installed.

```xml
<Project Sdk="ReactiveUI.RPF.Sdk/VERSION">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <UseWPF>true</UseWPF>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
</Project>
```

```sh
dotnet run
dotnet publish -c Release -r linux-x64
```

> [!IMPORTANT]
> **Limit: no X11 window support.** You need a Wayland session. X11 is the older Linux display system, and an X11-only session cannot show RPF windows.

## Check the compositor

**Wayland** is the system that modern Linux desktops use to show windows. The program that does the showing is called the **compositor**, and GNOME and KDE Plasma each have their own.

Not every compositor offers the same features. RPF cannot run without a few of them, and works with less comfort without others.

| Compositor feature | Needed? | What you lose without it |
| --- | --- | --- |
| `wl_compositor`, `wl_shm`, `xdg_wm_base` | Required. RPF stops with a `WaylandProtocolException`. | Nothing can be shown. |
| `wl_seat` | Needed for input. | Keyboard, mouse and touch. |
| `wl_data_device_manager` | Optional. | Copy, paste and drag between apps. |
| `zwp_text_input_manager_v3` | Optional. | The compositor's input method. RPF then tries IBus. |
| `zxdg_decoration_manager_v1` | Optional. | Title bars and borders. See below. |
| `wp_fractional_scale_manager_v1` with `wp_viewporter` | Optional. | Sharp scaling such as 150%. Whole numbers are used instead. |
| `zwp_tablet_manager_v2` | Optional. | Pen input. |
| `zxdg_exporter_v2` | Optional. | Attaching a file dialog to its owner window. |

## Give your window a title bar

The title bar and borders around a window are called its **decorations**. On Wayland your app does not get them automatically. The compositor draws them only if it offers that feature.

> [!WARNING]
> **Watch out: on GNOME a window has no title bar.** GNOME does not offer the decoration feature, and RPF does not draw its own decorations.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    offer{"Does the compositor offer zxdg_decoration_manager_v1?"}:::model
    offer -->|"yes"| drawn(["The compositor draws the title bar and borders"]):::view
    offer -->|"no, as on GNOME"| own(["Draw your own title bar with WindowChrome"]):::view
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

Draw your own title bar with `WindowChrome`. It marks part of your window as the area the user can drag.

```xml
<Window x:Class="Notes.MainWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        Width="600" Height="400">
  <DockPanel>
    <DockPanel DockPanel.Dock="Top" Height="36">
      <Button x:Name="CloseButton" DockPanel.Dock="Right" Content="Close" Click="Close_Click" />
      <TextBlock Text="Notes" VerticalAlignment="Center" Margin="12,0" />
    </DockPanel>
    <TextBox AcceptsReturn="True" />
  </DockPanel>
</Window>
```

> [!IMPORTANT]
> **Limit: create `WindowChrome` and set `WindowStyle` in C#.** The portable XAML compiler does not accept them yet.

```csharp
using System.Windows.Shell;

public MainWindow()
{
    InitializeComponent();
    WindowStyle = WindowStyle.None;
    WindowChrome.SetWindowChrome(this, new WindowChrome
    {
        CaptionHeight = 36,
        ResizeBorderThickness = new Thickness(6),
    });
    WindowChrome.SetIsHitTestVisibleInChrome(CloseButton, true);
}

private void Close_Click(object sender, RoutedEventArgs e) => Close();
```

`SetIsHitTestVisibleInChrome` lets the button receive clicks inside the drag area.

## Install fonts

RPF finds fonts with Fontconfig (`libfontconfig.so.1`), the usual Linux font service. Install fonts for every language your app shows, because text with no suitable font appears as empty boxes.

Without Fontconfig you can point RPF at font files with these environment variables:

- `RPF_FONT_PATH`
- `RPF_FONT_BOLD_PATH`
- `RPF_FONT_ITALIC_PATH`
- `RPF_FONT_BOLD_ITALIC_PATH`

Linux desktops do not ship Windows fonts such as Segoe UI. Text can therefore take a different width.

## Open and save files

`Microsoft.Win32.OpenFileDialog`, `SaveFileDialog` and `OpenFolderDialog` use GTK 3 on Linux. **GTK** is a widely used library for building Linux user interfaces. Install it on the computer that runs your app.

RPF does not use XDG desktop portals (the file dialog service that sandboxed apps use). Test dialogs inside any sandbox you ship in.

## Send messages with D-Bus

**D-Bus** is the message system that Linux programs use to talk to each other and to the desktop. If your app needs it, RPF has an optional package that you turn on in your project:

```xml
<PropertyGroup>
  <RPFBackend>Portable</RPFBackend>
  <RPFEnableLinuxDbus>true</RPFEnableLinuxDbus>
</PropertyGroup>
```

This adds `RPF.Linux.DBus`. Turning it on opens no connection. Your code connects when it needs to, and disposes the connection after.

```csharp
using RPF.Linux.DBus;

using var bus = await DBusConnection.ConnectSessionAsync();
string[] names = await bus.ListNamesAsync();
```

`ConnectSessionAsync` throws when `DBUS_SESSION_BUS_ADDRESS` is not set. The [`DBUS_SYSTEM_BUS_ADDRESS` variable](../getting-started/project-options.md#environment-variables) picks the system bus for `ConnectSystemAsync`.

> [!WARNING]
> **Watch out: reply handlers do not run on the UI thread.** Use `Dispatcher.InvokeAsync` before you touch a control.

With `WindowsWpf`, this property is error `RPF0007`.

## Show taskbar progress and jump lists

`TaskbarItemInfo` shows progress on your app's launcher entry, and `JumpList` adds a launcher menu. The desktop finds your app by the name of its `.desktop` file, which describes your app to the desktop. RPF uses the first of these names:

| Order | Source | What it is |
| --- | --- | --- |
| 1 | `RPF_DESKTOP_FILE_ID` | An environment variable that you set. |
| 2 | `GIO_LAUNCHED_DESKTOP_FILE` | A variable that the desktop sets when it starts your app. |
| 3 | The program name | Used when neither variable is set. |

RPF adds `.desktop` to the name if you leave it off. See all [environment variables](../getting-started/project-options.md#environment-variables).

```sh
RPF_DESKTOP_FILE_ID=com.example.Notes ./Notes
```

> [!WARNING]
> **Watch out: progress can be missing from the launcher.** Check that the name matches your installed `.desktop` file. The desktop must also support launcher entries, as KDE Plasma and Dash to Dock do.

## Choose a print server

Set the [`CUPS_SERVER` variable](../getting-started/project-options.md#environment-variables) to print through a server other than the local one. CUPS is the usual Linux printing service.

## Add screen reader support

Set `RPFEnableLinuxAtSpi` and start the bridge from your code. See [Accessibility](accessibility.md).

## Limits

- A Wayland app cannot set the keyboard layout or read the position of its own windows. Features that need them behave differently from Windows.
- File dialogs, child windows and input methods are still being completed. Test them on the desktops you support.

## Go deeper

### How it works

`RPF.Wayland` speaks the Wayland protocol itself. It does not use `libwayland-client`. `RPF.Platform.Linux` builds the window layer on it.

1. The client connects to the socket named by `WAYLAND_DISPLAY`, found under `XDG_RUNTIME_DIR`.
2. It binds `wl_compositor`, `wl_shm` and `xdg_wm_base`. A missing one throws.
3. It binds the optional features when they are first needed.
4. A window waits for the compositor to configure it before it shows.

A child window from `HwndSource` becomes a Wayland subsurface of its parent.

### Every option

| Environment variable | Effect |
| --- | --- |
| `RPF_RENDERER=cpu` | Turns GPU drawing off. |
| `RPF_RENDERER=gpu` | Allows a software GPU driver. |
| `RPF_IM_MODULE` | Chooses `ibus` or `wayland` text input. See [Text input and IME](text-input-and-ime.md). |
| `RPF_DESKTOP_FILE_ID` | Names your `.desktop` file for taskbar progress and jump lists. |
| `RPF_SERVO_ENGINE_PATH` | Points to the [web engine](web-browser-engine.md). |

RPF also reads `GTK_IM_MODULE`, `IBUS_ADDRESS`, `IBUS_ADDRESS_FILE`, `XDG_CURRENT_DESKTOP` and `DESKTOP_AUTOSTART_ID`.

`DBusConnection` also offers `ConnectSystemAsync` and `ConnectAsync` with an address. Its calls take a `CancellationToken`.

### Exceptions and edge cases

| Condition | Result |
| --- | --- |
| A required compositor feature is missing | `WaylandProtocolException`. |
| `XDG_RUNTIME_DIR` is not an absolute path | `WaylandProtocolException`. |
| The compositor does not answer a round trip in 10 seconds | `WaylandProtocolException`. |
| The compositor closes the connection | `WaylandProtocolException`. |

### Performance

GPU drawing is tried once, on the first thread that asks. Only that thread uses it. Other threads draw on the processor.

### Differences from WPF

- X11 sessions are not supported.
- A window cannot read or set its screen position.
- The compositor owns the keyboard layout.
- GNOME draws no title bar for RPF windows.
- File dialogs use GTK 3, not desktop portals.

### Source

- `src/RPF.Wayland/WaylandClient.cs` and `WaylandConnection.cs`
- `src/RPF.Platform.Linux/WaylandNativeWindowBackend.cs`
- `src/RPF.Platform/GpuRendering.cs`
- `src/RPF.Linux.DBus/DBusConnection.cs`

## See also

- [Native dependencies](native-dependencies.md)
- [System settings](system-settings.md)
- [Text input and IME](text-input-and-ime.md)
