# High contrast

`SystemParameters.HighContrast` follows the desktop, as in WPF, and `SystemParameters.StaticPropertyChanged` announces its changes with the property name `HighContrast` and no sender. The resource key `SystemParameters.HighContrastKey` resolves to the current value, and resource references are refreshed when it changes.

## Where the setting comes from

| Desktop | Setting |
|---|---|
| Windows | The high contrast flag of `SystemParametersInfo(SPI_GETHIGHCONTRAST)`, the one WPF reads. |
| Linux | The GNOME accessibility setting `org.gnome.desktop.a11y.interface high-contrast`, read through GLib settings when the schema is installed; otherwise, or in addition, a GTK theme whose name contains `HighContrast` forced through the `GTK_THEME` environment variable. |
| macOS | "Increase contrast" in the accessibility settings (`NSWorkspace.accessibilityDisplayShouldIncreaseContrast`). |

A desktop that has none of these reports no high contrast. KDE Plasma has no such switch of its own and is not detected.

`RPF.Presentation.PresentationRuntime.HighContrastSource` replaces the source: a host for another desktop, or a test, assigns an `IHighContrastSource`; assigning null returns to the desktop.

## When a change is noticed

WPF learns about a change from a window message. RPF has no such message on every desktop, so:

- the value is read again when it is older than a second;
- while anyone listens to `StaticPropertyChanged` (the triggers of the default styles do), the setting is read once a second and a change is announced;
- a host that is told about a change by its desktop calls `PresentationRuntime.NotifySystemSettingsChanged()`, which reads the setting and announces a change at once.

A listener is called on the thread it subscribed on when that thread has a dispatcher.

## Triggers

WPF's themes bind a `DataTrigger` to the static property by name, `{Binding Path=(SystemParameters.HighContrast)}`. RPF's `Binding` resolves such a path and follows the setting; see [static-property-bindings.md](static-property-bindings.md). The default styles RPF builds in code bind to an internal object with the same value instead, which needs no reflection.

## Verification

The sources are compiled for all three desktops. The tests run on Linux with a supplied source and with the `GTK_THEME` variable; the Windows and macOS sources and the GNOME setting itself have not been run against their desktops.
