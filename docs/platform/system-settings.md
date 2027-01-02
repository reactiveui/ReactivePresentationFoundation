# System settings

[Docs](../README.md) > [Platforms](README.md) > System settings

**In one line:** make your app follow the colors, fonts, contrast and scaling that your user chose.

People set up their computer to suit their eyes and taste, and a good app respects that. This page describes the `Portable` backend unless it says otherwise.

## Use the system colors

`SystemColors` holds the colors of the system. Each color has a matching [resource](../fundamentals/resources.md) key whose name ends in `Key`.

```xml
<StackPanel x:Name="Root">
    <TextBlock x:Name="Heading" Text="Settings" />
</StackPanel>
```

```csharp
Root.SetResourceReference(Panel.BackgroundProperty, SystemColors.WindowBrushKey);
Heading.SetResourceReference(TextBlock.ForegroundProperty, SystemColors.WindowTextBrushKey);
```

> [!TIP]
> **Reference the key, not the color.** Your element then changes when the user changes the setting.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    user(["1. The user changes a system color"]):::neutral
    colors(["2. SystemColors has the new value"]):::neutral
    reference(["3. Your resource reference looks up the key again"]):::model
    element(["4. The element shows the new color"]):::view
    user --> colors
    colors --> reference
    reference --> element
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

## Read sizes and fonts

`SystemParameters` holds sizes and switches. `SystemFonts` holds the fonts of the system.

```csharp
var dragDistance = SystemParameters.MinimumHorizontalDragDistance;
var animate = SystemParameters.ClientAreaAnimation;
var fontSize = SystemFonts.MessageFontSize;
```

Controls use the message font unless you set another. You do not need to set it yourself.

`SystemParameters` is still the WPF way to read these values. Some members date from old Windows computers, such as `IsSlowMachine` and `IsPenWindows`. RPF keeps them so that old code compiles. New code does not need them.

## Support high contrast

**High contrast** is a setting with strong colors for people who have trouble seeing. RPF switches its default control look to the Classic theme while it is on.

> [!WARNING]
> **Watch out: your own colors do not change by themselves.** Use system color keys, or check the setting.

This checks the setting:

```csharp
if (SystemParameters.HighContrast)
{
    Chart.Stroke = SystemColors.WindowTextBrush;
}
```

| System | Setting RPF reads |
| --- | --- |
| Windows | High contrast. |
| macOS | "Increase contrast". |
| Linux | The GNOME high contrast setting, or a `GTK_THEME` name that contains `HighContrast`. |

KDE Plasma's settings are not read for high contrast.

## Follow light and dark

`ThemeMode` switches your app to the Fluent theme, which has light and dark forms. Fluent is WPF's newest look. `ThemeMode.System` follows the operating system.

```csharp
#pragma warning disable WPF0001
Application.Current.ThemeMode = ThemeMode.System;
#pragma warning restore WPF0001
```

`ThemeMode` is marked experimental, as in WPF, so the compiler raises `WPF0001`. See [Themes](../fundamentals/themes.md).

How RPF decides between light and dark:

| System | Source |
| --- | --- |
| Windows | The Windows app color setting. |
| Linux | The window color of your [GTK](linux.md) theme. A dark window color means dark. |
| macOS | The system appearance, light or dark. |

Your app follows a change while it runs.

> [!NOTE]
> **macOS keeps system colors light in dark mode.** `SystemColors` stays a light set there, as it does on Windows. Windows without a theme mode keep a light title bar. Only the theme mode turns dark.

## Handle scaling

High-resolution screens have very small pixels, so the system enlarges everything to keep it readable. **Scaling** is how much it enlarges: at 150%, each device-independent unit covers 1.5 pixels. You may also see this given as DPI (dots per inch).

Your layout handles scaling without any code. You only need the number when you work in pixels, such as when you create a [bitmap](../graphics/images-and-bitmaps.md).

```csharp
using System.Windows.Media;

DpiScale dpi = VisualTreeHelper.GetDpi(this);
int pixelWidth = (int)Math.Ceiling(ActualWidth * dpi.DpiScaleX);
```

The window raises `DpiChanged` when it moves to a screen with another scale. This example observes it.

```csharp
using ReactiveUI.Primitives;

IDisposable scale = this.ObserveDpiChanged()
    .Subscribe(static e => Console.WriteLine(e.NewDpi.DpiScaleX));
Closed += (_, _) => scale.Dispose();
```

On Linux, sharp scaling such as 150% needs support from the compositor. See [Linux](linux.md).

## Watch a setting change

`SystemParameters` raises `StaticPropertyChanged` with the name of the setting. This example observes the high contrast setting.

```csharp
using ReactiveUI.Primitives;

IDisposable contrast = SystemParameters.ObserveStaticPropertyChanged()
    .Where(static e => e.PropertyName == nameof(SystemParameters.HighContrast))
    .Subscribe(static _ => Console.WriteLine(SystemParameters.HighContrast));
```

## Where Linux values come from

RPF reads GNOME, KDE and GTK settings on Linux. It reads screen sizes and scale from the [compositor](linux.md).

On KDE Plasma, `IconWidth` and `IconHeight` use the Folder View size for the primary screen and active desktop activity. RPF reads `plasma-org.kde.plasma.desktop-appletsrc` and the activity manager state. The [Folder View slider](https://github.com/KDE/plasma-desktop/blob/Plasma/6.8/containments/desktop/package/contents/config/main.xml) stores an index. RPF checks the [Plasma migration record](https://github.com/KDE/plasma-desktop/blob/master/desktoppackage/contents/updates/maintain_max_icon_size.js) to distinguish the two size scales. When RPF cannot identify one desktop or the index is invalid, it checks `DesktopIcons/Size` in `kdeglobals`.

A setting that RPF cannot read has the value of a standard Windows desktop.

## Window dimensions

`WindowResizeBorderThickness` uses the vertical resize border width for the sides and the horizontal resize border height for the top and bottom. `WindowNonClientFrameThickness` adds `WindowCaptionHeight` to the top. Each component uses its own fallback when the desktop supplies only some dimensions.

On macOS, RPF asks AppKit for the frame of a titled window and the regular scroller thickness in the user's preferred style. These measurements use logical points. AppKit windows have no resize border, so the resize border keeps the portable size of 4. [Custom window chrome](../controls/window.md) uses it as the area that starts a resize.

## Where macOS colors come from

RPF reads the colors of AppKit, such as the accent color, the selection and the link color. It reads them in the light appearance. With **Increase contrast** on, it reads them in the current appearance. The lighter and darker accent colors are computed from the accent color, because macOS has no such shades.

## Supply your own values

The namespace `RPF.Presentation` has hooks for hosts and tests. Set them on the class `PresentationRuntime`.

| Hook | Replaces |
| --- | --- |
| `SystemMetricsSource` (`ISystemMetricsSource`) | Sizes, switches and fonts. |
| `SystemColorSource` (`ISystemColorSource`) | System colors, and whether `ThemeMode.System` is light. |
| `HighContrastSource` (`IHighContrastSource`) | The high contrast switch. |

Call `PresentationRuntime.NotifySystemSettingsChanged()` after your source changes. These types exist only in portable builds, so put the code inside `#if RPF_PORTABLE`.

## Limits

- Linux hosts without window manager metrics use the portable resize border, caption and scrollbar sizes. macOS also uses portable resize borders and sizes for controls without direct AppKit equivalents.
- On Linux, settings are read for Wayland desktops. See [Linux](linux.md).
- The desktop's own "prefer dark" switch is not read on Linux. Only the GTK theme colors are.

## Go deeper

### How it works

`SystemParameters`, `SystemColors` and `SystemFonts` ask a source object for each value. `PresentationRuntime` holds those sources, and you can replace them.

On Linux, RPF reads desktop settings files under `XDG_CONFIG_HOME`, including the GTK 3 and GTK 4 `settings.ini` files and KDE's `kdeglobals`. It keeps each parsed file in memory. It looks at the file time again no more than once a second.

`NotifySystemSettingsChanged` drops the cached metrics and refreshes the system colors. See the type rows in [core types](../reference/system-windows-core.md).

### Every option

| Member | Effect |
| --- | --- |
| `PresentationRuntime.DesktopMetricsSource` | The built-in source. Wrap it when you replace only some values. |
| `SystemMetricsSource`, `SystemColorSource`, `HighContrastSource` | Setting one refreshes the values that depend on it. |
| `NotifySessionEnding(reason)` | For custom hosts. Raises `SessionEnding` and returns `false` if a handler cancels. |

### Threading

Set the sources and call `NotifySystemSettingsChanged` on the application's UI thread.

### Performance

Reading a setting is cheap after the first read. A settings file is parsed again only when its time stamp or change signal changes.

### Differences from WPF

- Linux and macOS report many Windows sizes as fixed values.
- Linux does not read the desktop's "prefer dark" switch.
- macOS has no accent shades. RPF computes `AccentColorLight1` to `AccentColorDark3` from the accent color.

### Source

- `src/RPF.PresentationFramework/PresentationRuntime.cs`
- `src/RPF.PresentationFramework/LinuxDesktopSettings.cs`
- `src/RPF.PresentationFramework/LinuxMetricsSource.cs`
- `src/RPF.PresentationFramework/LinuxSystemColors.cs`
- `src/RPF.Platform/Platforms/macos/MacSystemColorSource.cs`

## See also

- [Themes](../fundamentals/themes.md)
- [Accessibility](accessibility.md)
- [Text and fonts](../graphics/text-and-fonts.md)
