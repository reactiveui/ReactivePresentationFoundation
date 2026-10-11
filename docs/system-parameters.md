# System parameters, system fonts and the input language

`SystemParameters` and `SystemFonts` follow the desktop where RPF can read the setting. Where it cannot, they keep the constants of a 1920 by 1080 Windows desktop at 96 DPI, which is what they were before. High contrast and the system colors have their own pages: [system-parameters-high-contrast.md](system-parameters-high-contrast.md).

## Sources

A value is looked up in this order, and the first source that has it wins:

1. `PresentationRuntime.SystemMetricsSource`, which a platform host or a test installs. It replaces the desktop; a host that only knows some metrics answers the others from `PresentationRuntime.DesktopMetricsSource`.
2. The desktop RPF is running on: Windows, macOS, or GNOME, KDE and GTK on Linux.
3. The portable constant.

A value is read when first used and again when it is older than a second. `SystemParameters.StaticPropertyChanged` is raised for each parameter that differs when the platform reports a change, and the `SystemParameters.*Key` and `SystemFonts.*Key` dynamic resources are refreshed. `PresentationRuntime.NotifySystemSettingsChanged()` reads everything now and announces what differs. Every listener is called on the thread it subscribed on.

## Refresh cost

A refresh reports a change only when a value a consumer can see changed: the first refresh only takes the values as its baseline, and a font whose family is not installed before and after the change, with the same size, weight, style and decorations, is the same font. Nothing polls where the host reports changes itself (Windows: `WM_SETTINGCHANGE`, which the host turns into `PresentationRuntime.NotifySystemSettingsChanged()`). Where it cannot (Linux, macOS, a source a host or a test supplied), the settings are looked at once a second while anyone listens. On Linux that look is the modification times of the files the settings live in (the dconf user database that GSettings writes, the KDE `kdeglobals` and `kcminputrc`, the GTK `settings.ini` files): five file system calls and no allocation while none was written to. When one was, the settings are read once, each setting once, into a snapshot that answers every later question until the next change. A host-driven refresh of an unchanged Linux desktop therefore reads no setting either. Measured on the Linux test machine (no GSettings schemas, no KDE or GTK files installed, so there was little to read): one refresh of the watcher cost 8.7 microseconds and 32 bytes before this change and costs 6.0 microseconds and no allocation now (43 metric and 6 font questions to the source, as before); the dconf, KDE and GTK reads of a real desktop are what the stamp saves. A host-driven `PresentationRuntime.NotifySystemSettingsChanged()` costs about 570 microseconds and 227 KB, almost all of it the capture of the system color palette (`SystemColorPalette.Refresh`), which builds a brush for each color on every call; that is not part of the watcher and is left as it is.

Listeners get the name of the parameter that changed with a null sender, as in WPF. The four edges of `WorkArea` are announced once, as `WorkArea`. `MenuPopupAnimation`, `ToolTipPopupAnimation` and `ComboBoxPopupAnimation` are derived from the animation switches, as in WPF, and announced with them.

## Where the values come from

| Parameter | Windows | Wayland (Linux) | GNOME, KDE, GTK (Linux) | macOS |
|---|---|---|---|---|
| `PrimaryScreenWidth`, `PrimaryScreenHeight` | `GetSystemMetrics(SM_CXSCREEN, SM_CYSCREEN)` over the system DPI | the first `wl_output`: the `zxdg_output_v1` logical size when the compositor offers it, else mode over integer scale, swapped for a rotated output | constant | `CGDisplayBounds` of the main display |
| `VirtualScreenLeft`, `Top`, `Width`, `Height` | `SM_XVIRTUALSCREEN` and the others | the union of the `wl_output`s, by their logical position (`zxdg_output_v1`, else the `geometry` position) | constant | the union of the active displays |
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
| `CursorWidth`, `CursorHeight` | `GetSystemMetrics(SM_CXCURSOR, SM_CYCURSOR)` | constant | GNOME `cursor-size` (`org.gnome.desktop.interface`); KDE `cursorSize` (`kcminputrc`, group `Mouse`); GTK `gtk-cursor-theme-size` | constant |
| `IconWidth`, `IconHeight` | `GetSystemMetrics(SM_CXICON, SM_CYICON)` | constant | KDE `Size` of the group `DesktopIcons` (`kdeglobals`); GNOME and GTK have no setting | constant |
| `SmallIconWidth`, `SmallIconHeight` | `GetSystemMetrics(SM_CXSMICON, SM_CYSMICON)` | constant | KDE `Size` of the group `SmallIcons`; GTK the `gtk-menu` entry of `gtk-icon-sizes` (width and height apart); GNOME has no setting | constant |
| System fonts | `SPI_GETNONCLIENTMETRICS`, `SPI_GETICONTITLELOGFONT` | the desktop below | see below | `NSFont` sizes with Helvetica Neue |

A cursor or icon size of zero or less, or one that is not a number, is no setting (GTK and GNOME use zero for "the default of the theme"), and the constant of the portable default stays: 32 for the cursor and the icon, 16 for the small icon. The sizes are read with the other settings in one snapshot, so a change of `kdeglobals`, `kcminputrc`, `settings.ini` or the dconf database raises `StaticPropertyChanged` for the six names. The KDE icon groups are the ones of `KIconLoader` (desktop and small); `SM_CXICON` has no exact KDE counterpart, and the desktop group, which has the same default of 32, is the closest. The GTK icon size `gtk-menu` is the size GTK draws menu icons at.

Every other `SystemParameters` property, including the window frame, scroll bar, caption button and menu metrics, `PowerLineStatus` and `UxThemeName`, is a constant on every platform except `HighContrast`. For the Linux desktops this is a finding, not an omission: GNOME (GSettings), KDE (`kdeglobals`, `kcminputrc`, `kwinrc`) and GTK (`settings.ini`) do not store the width of a scroll bar, the height of a title bar, the width of a window border or the height of a menu bar in a place RPF can read (the border size of KDE is a name such as `Normal` whose pixels belong to the decoration theme); they come from the drawing of the theme (GTK CSS, the window decoration theme) which RPF does not evaluate. The settings portal (`org.freedesktop.portal.Settings`) has the colour scheme, the accent colour and the contrast, and no lengths. They stay constant until RPF reads a theme. Windows still answers the other metrics with constants too.

The double click interval and size are not part of the WPF surface. RPF reads them and gives them to its own double click detection: Windows `GetDoubleClickTime` and `SM_CXDOUBLECLK`; GNOME `double-click`; KDE `DoubleClickInterval`; GTK `gtk-double-click-time` and `gtk-double-click-distance`; macOS `NSEvent.doubleClickInterval`. The caret blink time is read the same way (`GetCaretBlinkTime`, GNOME `cursor-blink-time`, GTK `gtk-cursor-blink-time`) and no framework code reads it yet.

## Linux settings

GNOME keeps its settings in GSettings; the schemas are read through GLib when they are installed. On GNOME, Unity, Pantheon and Budgie the schema defaults count. On any other desktop only a value somebody set counts, so an untouched GNOME schema on a KDE machine does not hide the KDE value. On KDE, `kdeglobals` and `kcminputrc` in the configuration directory (`XDG_CONFIG_HOME`, otherwise `~/.config`) come first. The GTK settings file `gtk-3.0/settings.ini` (then `gtk-4.0/settings.ini`) is the common ground of the other desktops. Files are read again when their modification time changes.

Linux screens come from the Wayland compositor. RPF has no X11 display server client, so an X11 session has the constants.

### Wayland outputs

- **Removal.** `wl_registry.global_remove` of an output drops it from the screens, releases it (`wl_output.release` from version 3) and destroys its `xdg_output`. When the primary output goes, the next one becomes primary. A `SystemParameters` change notification follows (`PresentationRuntime.NotifySystemSettingsChanged`), so `PrimaryScreenWidth`, `PrimaryScreenHeight`, `WorkArea`, `VirtualScreen*` and the maximized sizes are read again.
- **Logical geometry.** When the compositor has `zxdg_output_manager_v1`, every output gets a `zxdg_output_v1` (the manager is bound at version 3 at most; an output that is announced before the manager gets one when the manager appears). `logical_position` and `logical_size` replace the position of `wl_output.geometry` and the size computed from the mode and the integer scale, which is the only value for a fractional scale or for an output whose mode is not shown at its native size. From version 3 the changes are applied with `wl_output.done`; before version 3 the `done` event of the `zxdg_output_v1` ends the group. A group of changes raises one notification.
- **Fractional scale.** When the compositor has `wp_fractional_scale_manager_v1`, each window asks for the preferred scale of its surface (`wp_fractional_scale_v1`, a multiple of 1/120). `WaylandWindow.FractionalScale` exposes it and a change raises the notification. When the compositor also has `wp_viewporter`, the window renders at it: the buffer is allocated at the logical size times the scale rounded half away from zero, the viewport destination is the logical size and the buffer scale is 1. DPI, pointer and touch coordinates, popups and subsurfaces use the fraction; without the viewporter the integer scale is used. `SystemParameters` DPI follows the announced fraction.


## Fonts

`SystemFonts` has the six fonts of WPF. The message font is the font of the interface: GNOME `font-name` scaled by `text-scaling-factor`, KDE `General/font`, GTK `gtk-font-name`. The caption font is the title bar font (GNOME `titlebar-font`, KDE `WM/activeFont`), the menu font is the one of KDE `General/menuFont`, and the others use the interface font. Sizes in points become device-independent units at 96 per 72. The family is the one of the desktop when the system font collection has it and Segoe UI, as before, when it does not. A font is the same object until the desktop changes it. The default font of controls (`FontFamily`, `FontSize`, `FontStyle` and `FontWeight` of an element that sets none, which is the message font) follows the desktop: the root of a window takes the message font when the window is shown, and again whenever a refresh finds a font changed, on the thread of the host that reported the change and of every listening thread; the elements below inherit it. A root that has a font of its own keeps it. The `SystemFonts.*Key` resources follow as well.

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

## Layout of closed windows

When a presentation source is disposed or loses its root (a window closes), the pending measure and arrange requests of its tree are dropped from the layout queue of the thread, which belongs to the dispatcher and not to the window. Before, the next window shown on that thread laid the closed tree out, which needs a text measurer when the tree has text. The tree keeps its dirty flags and is laid out again when something asks (a visual brush of the window, a new source). The read-only input state of an element (`IsMouseOver` and the like), which WPF registers without framework metadata, no longer invalidates measure.

## Not done

The macOS input language (`TISCopyCurrentKeyboardInputSource`) is not implemented.

## Verification

Verified on Linux. Not verified on Windows or macOS.

On Linux the mapping from settings to metrics and fonts, the notification and the Wayland output events are tested. The Windows source is compiled and its mapping from raw answers to values is tested; the calls themselves have not been made on Windows. The macOS source is only compiled.
