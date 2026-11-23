# System parameters, system fonts and the input language

`SystemParameters` and `SystemFonts` follow the desktop where RPF can read the setting. Where it cannot, they keep the constants of a 1920 by 1080 Windows desktop at 96 DPI, which is what they were before. High contrast and the system colors have their own pages: [system-parameters-high-contrast.md](system-parameters-high-contrast.md).

## Sources

A value is looked up in this order, and the first source that has it wins:

1. `PresentationRuntime.SystemMetricsSource`, which a platform host or a test installs. It replaces the desktop; a host that only knows some metrics answers the others from `PresentationRuntime.DesktopMetricsSource`.
2. The desktop RPF is running on: Windows, macOS, or GNOME, KDE and GTK on Linux.
3. The portable constant.

A value is read when first used and again when it is older than a second. `SystemParameters.StaticPropertyChanged` is raised for each parameter that differs when the platform reports a change, and the `SystemParameters.*Key` and `SystemFonts.*Key` dynamic resources are refreshed. `PresentationRuntime.NotifySystemSettingsChanged()` reads everything now and announces what differs; while anyone listens, the settings are also read once a second. Every listener is called on the thread it subscribed on.

Listeners get the name of the parameter that changed with a null sender, as in WPF. The four edges of `WorkArea` are announced once, as `WorkArea`. `MenuPopupAnimation`, `ToolTipPopupAnimation` and `ComboBoxPopupAnimation` are derived from the animation switches, as in WPF, and announced with them.

## Where the values come from

| Parameter | Windows | Wayland (Linux) | GNOME, KDE, GTK (Linux) | macOS |
|---|---|---|---|---|
| `PrimaryScreenWidth`, `PrimaryScreenHeight` | `GetSystemMetrics(SM_CXSCREEN, SM_CYSCREEN)` over the system DPI | the first `wl_output`: mode over scale, swapped for a rotated output | constant | `CGDisplayBounds` of the main display |
| `VirtualScreenLeft`, `Top`, `Width`, `Height` | `SM_XVIRTUALSCREEN` and the others | the union of the `wl_output`s, by their `geometry` position | constant | the union of the active displays |
| `WorkArea` | `SPI_GETWORKAREA` | the primary output: a Wayland client sees no task bar | constant | `NSScreen.visibleFrame` of the first screen |
| `FullPrimaryScreenWidth`, `Height`, `MaximizedPrimaryScreenWidth`, `Height` | `SM_CXFULLSCREEN`, `SM_CYMAXIMIZED` and the others | the work area | constant | the work area |
| `MinimumHorizontalDragDistance`, `Vertical` | `SM_CXDRAG`, `SM_CYDRAG` | constant | GNOME `drag-threshold`; KDE `StartDragDist`; GTK `gtk-dnd-drag-threshold` | constant |
| `MouseHoverTime`, `Width`, `Height` | `SPI_GETMOUSEHOVERTIME`, `WIDTH`, `HEIGHT` | constant | constant | constant |
| `WheelScrollLines` | `SPI_GETWHEELSCROLLLINES` | constant | KDE `WheelScrollLines`; otherwise constant | constant |
| `KeyboardDelay`, `KeyboardSpeed` | `SPI_GETKEYBOARDDELAY`, `SPI_GETKEYBOARDSPEED` | the repeat info of `wl_keyboard`, as the Windows scale | GNOME `delay`, `repeat-interval`; KDE `RepeatDelay`, `RepeatRate` | `NSEvent.keyRepeatDelay`, `keyRepeatInterval` |
| `CaretWidth` | `SPI_GETCARETWIDTH` | constant | constant | constant |
| `SwapButtons` | `SM_SWAPBUTTON` | constant | GNOME `left-handed`; KDE `MouseButtonMapping` | constant |
| `IsMousePresent` | `SM_MOUSEPRESENT` | the pointer capability of the seat | constant | constant |
| `IsMouseWheelPresent`, `IsPenWindows`, `IsTabletPC` | `SM_MOUSEWHEELPRESENT`, `SM_PENWINDOWS`, `SM_TABLETPC` | constant | constant | constant |
| `MenuShowDelay` | `SPI_GETMENUSHOWDELAY` | constant | GTK `gtk-menu-popup-delay` | constant |
| `ClientAreaAnimation`, `MenuAnimation`, `ToolTipAnimation`, `ComboBoxAnimation`, `UIEffects` and the fade and smooth scrolling switches | the matching `SPI_GET...` | constant | GNOME `enable-animations`; KDE `AnimationDurationFactor` of 0; GTK `gtk-enable-animations` | off when "Reduce motion" is on (`accessibilityDisplayShouldReduceMotion`); the fade and smooth scrolling switches are constant |
| `MinimizeAnimation` | `SPI_GETANIMATION` | constant | the animation switch | the animation switch |
| System fonts | `SPI_GETNONCLIENTMETRICS`, `SPI_GETICONTITLELOGFONT` | the desktop below | see below | `NSFont` sizes with Helvetica Neue |

Every other `SystemParameters` property, including the window frame, scroll bar, caption button, menu and icon metrics, `PowerLineStatus` and `UxThemeName`, is a constant on every platform except `HighContrast`.

The double click interval and size are not part of the WPF surface. RPF reads them and gives them to its own double click detection: Windows `GetDoubleClickTime` and `SM_CXDOUBLECLK`; GNOME `double-click`; KDE `DoubleClickInterval`; GTK `gtk-double-click-time` and `gtk-double-click-distance`; macOS `NSEvent.doubleClickInterval`. The caret blink time is read the same way (`GetCaretBlinkTime`, GNOME `cursor-blink-time`, GTK `gtk-cursor-blink-time`) and no framework code reads it yet.

## Linux settings

GNOME keeps its settings in GSettings; the schemas are read through GLib when they are installed. On GNOME, Unity, Pantheon and Budgie the schema defaults count. On any other desktop only a value somebody set counts, so an untouched GNOME schema on a KDE machine does not hide the KDE value. On KDE, `kdeglobals` and `kcminputrc` in the configuration directory (`XDG_CONFIG_HOME`, otherwise `~/.config`) come first. The GTK settings file `gtk-3.0/settings.ini` (then `gtk-4.0/settings.ini`) is the common ground of the other desktops. Files are read again when their modification time changes.

Linux screens come from the Wayland compositor. RPF has no X11 display server client, so an X11 session has the constants.

## Fonts

`SystemFonts` has the six fonts of WPF. The message font is the font of the interface: GNOME `font-name` scaled by `text-scaling-factor`, KDE `General/font`, GTK `gtk-font-name`. The caption font is the title bar font (GNOME `titlebar-font`, KDE `WM/activeFont`), the menu font is the one of KDE `General/menuFont`, and the others use the interface font. Sizes in points become device-independent units at 96 per 72. The family is the one of the desktop when the system font collection has it and Segoe UI, as before, when it does not. A font is the same object until the desktop changes it. The default font of controls is taken when the framework starts and does not follow a later change; the `SystemFonts.*Key` resources do.

## Input language

`InputLanguageManager.CurrentInputLanguage`, `AvailableInputLanguages` and the `InputLanguageChanged` and `InputLanguageChanging` events follow the keyboard layouts of the platform. RPF registers a source with the manager of each thread that shows a window; a source an application registers afterwards replaces it.

| Platform | Layouts | Current layout | Change | Setting `CurrentInputLanguage` |
|---|---|---|---|---|
| Windows | `GetKeyboardLayoutList`, the language of each handle | `GetKeyboardLayout` | `WM_INPUTLANGCHANGE` | `ActivateKeyboardLayout` |
| Wayland | the layouts of the xkb keymap the compositor sent, mapped from their names ("English (US)", "German", ...) to a culture | the group of the `modifiers` event of `wl_keyboard` | a new keymap or a new group | not possible: Wayland has no request for it, the compositor owns the layout, so the layout stays |
| macOS | not implemented | the culture of the process | none | no effect |

A layout whose name is not one of the known languages is the invariant culture. On Linux without a Wayland compositor the manager keeps the culture of the process.

## RPF additions

The following public types in `RPF.Presentation` are RPF-only: `ISystemMetricsSource`, `SystemMetric`, `SystemFontRole`, `SystemFontDescription`, `PresentationRuntime.SystemMetricsSource` and `PresentationRuntime.DesktopMetricsSource`. They are the seam through which a platform host adds what only it knows and a test simulates a change.

## Verification

Verified on Linux. Not verified on Windows or macOS.

On Linux the mapping from settings to metrics and fonts, the notification and the Wayland output events are tested. The Windows source is compiled and its mapping from raw answers to values is tested; the calls themselves have not been made on Windows. The macOS source is only compiled.
