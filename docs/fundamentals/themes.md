# Themes

[Docs](../README.md) > [Fundamentals](README.md) > Themes

**In one line:** a theme is the built-in look of all the controls: their colors, borders and shapes.

Your app gets one without any work. You can also choose another.

## Choose a theme

The SDK includes all of these packages.

| Package | Look |
| --- | --- |
| `RPF.PresentationFramework.Aero2` | The default. |
| `RPF.PresentationFramework.Aero` | The Windows Vista and 7 style. |
| `RPF.PresentationFramework.AeroLite` | A flat form of Aero. |
| `RPF.PresentationFramework.Classic` | The old gray Windows style. Used in high contrast. |
| `RPF.PresentationFramework.Luna` | The Windows XP style: blue, olive green or silver. |
| `RPF.PresentationFramework.Royale` | The Windows XP Media Center style. |
| `RPF.PresentationFramework.Fluent` | A modern style with light and dark modes. |

For a new app, keep the default or [use Fluent](#use-the-fluent-theme). `Aero`, `AeroLite`, `Classic`, `Luna` and `Royale` copy the looks of older Windows versions. RPF includes them because WPF has them. Choose one only when an existing app needs that look.

## Know which theme you get by default

The default look is Aero2 on Windows, Linux and macOS. When the operating system is in high contrast mode, RPF uses Classic. High contrast is a setting with strong colors for people who have trouble seeing.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    mode{"Is ThemeMode None?"}:::neutral
    contrast{"Is high contrast on?"}:::neutral
    fluentContrast{"Is high contrast on?"}:::neutral
    aero(["Aero2"]):::model
    classic(["Classic"]):::view
    fluent(["Fluent, light or dark"]):::view
    fluentHigh(["Fluent high contrast"]):::view
    mode -->|"yes"| contrast
    mode -->|"no"| fluentContrast
    contrast -->|"no"| aero
    contrast -->|"yes"| classic
    fluentContrast -->|"no"| fluent
    fluentContrast -->|"yes"| fluentHigh
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

## Use the Fluent theme

`ThemeMode` turns on the Fluent theme for the whole app or one window. Set it in C#.

```csharp
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
#pragma warning disable WPF0001
        ThemeMode = ThemeMode.System;
#pragma warning restore WPF0001
    }
}
```

| Value | Effect |
| --- | --- |
| `None` | Use the normal theme. This is the default. |
| `Light` | Fluent in light colors. |
| `Dark` | Fluent in dark colors. |
| `System` | Fluent that follows the operating system. |

> [!NOTE]
> **`ThemeMode` is marked experimental.** WPF marks it the same way. The compiler raises the `WPF0001` diagnostic until you turn it off, as above.

`Window.ThemeMode` sets one window.

> [!WARNING]
> **Watch out: old colors after a switch.** After you switch Fluent modes, parts of a control that copy a color from the control may keep the old color.

## Use one of the older themes

Merge its dictionary into your [resources](resources.md#split-resources-into-files).

```csharp
var luna = new ResourceDictionary
{
    Source = new Uri(
        "/PresentationFramework.Luna;component/themes/Luna.NormalColor.xaml",
        UriKind.Relative),
};
Application.Current.Resources.MergedDictionaries.Add(luna);
```

Other file names include `Luna.Metallic.xaml`, `Luna.HomeStead.xaml` and `Aero.NormalColor.xaml` in the `Aero` package.

## Follow the system colors

`SystemColors` gives the colors of the operating system. Each value has a matching key with `Key` on the end. Linking by the key updates your app when the user changes their settings.

```csharp
panel.SetResourceReference(Panel.BackgroundProperty, SystemColors.WindowBrushKey);
text.SetResourceReference(TextBlock.ForegroundProperty, SystemColors.WindowTextBrushKey);
```

On Linux, the colors come from the desktop's settings.

## Read system settings

`SystemParameters` gives sizes and settings, such as `HighContrast` and `VerticalScrollBarWidth`. The example observes the high contrast setting.

> [!IMPORTANT]
> **Limit: many values are fixed outside Windows.** Values such as window frame, scroll bar and title bar sizes are fallbacks, not the real system settings.

```csharp
using ReactiveUI.Primitives;

IDisposable subscription = SystemParameters.ObserveStaticPropertyChanged()
    .Where(static e => e.PropertyName == nameof(SystemParameters.HighContrast))
    .Subscribe(static _ => Console.WriteLine($"High contrast: {SystemParameters.HighContrast}"));

subscription.Dispose();
```

`SystemFonts` gives the fonts of the system.

## Go deeper

[`ThemeMode`, `SystemColors` and `SystemParameters`](../reference/system-windows-framework.md) are listed in the reference. The theme packages are in the [themes reference](../reference/themes.md).

### How it works

A control finds its theme style by its `DefaultStyleKey`, which is usually its own type. RPF registers some defaults in code and builds the rest from theme dictionaries.

It looks in the current theme dictionary first and then in the generic one. The current theme is `Aero2`, or `Classic` in high contrast. `Luna`, `Royale`, `Aero` and `AeroLite` are never chosen for you.

A theme dictionary loads on first use and is then cached. RPF seals its styles and freezes its brushes. High contrast is read again at most once a second.

Setting `ThemeMode` adds a Fluent dictionary to the merged dictionaries:

| Value | Dictionary |
| --- | --- |
| `Light` | `Fluent.Light.xaml` |
| `Dark` | `Fluent.Dark.xaml` |
| `System` | `Fluent.xaml` with light or dark colors |
| Any value in high contrast | `Fluent.HC.xaml` |

It also sets the window style, the dark title bar and the backdrop. Adding a Fluent dictionary yourself sets `ThemeMode` to match.

With `System`, Windows reads the app light or dark setting from the registry. Linux and macOS judge the brightness of `SystemColors.WindowColor`.

### Every option

| Member | Type | Default | Effect |
| --- | --- | --- | --- |
| `Application.ThemeMode`, `Window.ThemeMode` | `ThemeMode` | `None` | Turns on Fluent. |
| `ThemeMode.Value` | `string` | `None` | The name of the mode. |
| `FrameworkElement.OverridesDefaultStyle` | `bool` | `false` | `true` skips the theme style. |
| `FrameworkElement.DefaultStyleKey` | `object` | Set by each control | The key of the theme style. Protected. |
| `ThemeInfoAttribute` | assembly attribute | | Says where an assembly keeps its theme dictionaries. |

### Exceptions and edge cases

| Exception | When |
| --- | --- |
| `ArgumentException` | `ThemeMode` gets a value other than `None`, `Light`, `Dark` or `System`. |
| `InvalidOperationException` | The theme entry for a type is not a `Style`. |

### Threading

Set `ThemeMode` on the UI thread. Theme dictionaries are shared by all threads.

### Extend or replace it

Define a theme resource key in your application resources to replace that entry. Set `OverridesDefaultStyle` to drop the theme style of one element.

In WPF, a library provides its default looks in a `Themes/Generic.xaml` file. It can add a file for each theme. The `ThemeInfo` assembly attribute says where they are.

### Differences from WPF

- The `Portable` backend does not load your library's `Themes/Generic.xaml` by itself. See [control templates](templates.md#differences-from-wpf).
- The theme does not follow the Windows visual style. It is `Aero2`, or `Classic` in high contrast.
- On Linux, system settings are read for Wayland desktops only.
- The Fluent window backdrop needs Windows, or a Linux desktop that supports blur, such as KDE. Other systems show a plain background.

### Source

- `src/RPF.PresentationFramework/UxThemeWrapper.cs`
- `src/RPF.PresentationFramework/SystemResources.cs`
- `src/RPF.PresentationFramework/DefaultControlStyle.cs`
- `src/RPF.PresentationFramework/ThemeManager.cs`

## See also

- [Resources](resources.md)
- [Styles and triggers](styles-and-triggers.md)
- [Platforms](../platform/README.md)
