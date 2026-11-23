# Small parity fixes

A set of small gaps that were confirmed in the code and closed: printing from the document viewers, the opening animation of popups, `SoundPlayerAction`, `Image.ImageFailed`, the widening of strokes, `MessageBox` on macOS, and events that nothing raised. Each section says what works, what does not, and what was checked. Every section ends with the platforms it was verified on.

## Printing from the document viewers

`ApplicationCommands.Print` and `ApplicationCommands.CancelPrint` work on `DocumentViewerBase` (so on `DocumentViewer` and `FlowDocumentPageViewer`), `FlowDocumentReader` and `FlowDocumentScrollViewer`, and so do their `Print()` and `CancelPrint()` methods.

- `Print()` shows the print dialog of RPF (`PrintDialog`). When the user prints, the document is written to the chosen print queue in the background with `XpsDocumentWriter.WriteAsync`: a `FixedDocumentSequence` and a `FixedDocument` as they are, any other document through its `DocumentPaginator`. `CancelPrint()` cancels the write.
- `Print` can execute when the viewer has a document and no job is under way (and, for `FlowDocumentReader`, when `IsPrintEnabled` is true). `CancelPrint` can execute only while a job is under way. As in WPF, only one job per viewer.
- A flow document in `FlowDocumentPageViewer` and `FlowDocumentScrollViewer` is printed on the page of the printer: its page size, page padding (and, in the scroll viewer, column width) are changed for the job so that the text stays in the area the printer can print on, and are restored when the job ends or is canceled. The scroll viewer disables selection meanwhile. While a flow viewer prints, its other commands are disabled.
- `OnPrintCompleted` is called when the job completes; a canceled job only restores the document. `FlowDocumentReader` prints through the viewer of its current viewing mode.
- `System.Printing` gets an internal entry point, `PrintQueue.BeginPrintDocument`, that PresentationFramework calls (PresentationFramework only sees the first-stage `System.Printing` assembly; the complete assembly implements it). With only the first-stage assembly loaded the job fails with `NotSupportedException`, as `PrintDialog.PrintDocument` does.

Differences from WPF: the layout of the page views is not suspended while a flow document is printed, so a visible page viewer shows the document at the page size of the printer until the job ends. A print job started through `PrintDialog` never raises `XpsDocumentWriter.WritingCancelled` in RPF; a canceled write is reported through `WritingCompleted` with `Cancelled` set, and that is what the viewers observe.

Verified on Linux. Not verified on Windows or macOS.

## Popup opening animation

`Popup.PopupAnimation` is applied when `AllowsTransparency` is true, with the length WPF uses (150 ms): `Fade` animates the opacity of the root of the popup from 0 to 1; `Slide` translates the content vertically into place, from above, or from below when the popup lies above its target; `Scroll` also translates it horizontally, from the left, or from the right when the popup lies left of its target (reversed when the child flows the other way than the popup). The animation starts when the popup is shown and is stopped when it closes or opens again. A popup that is not transparent, or whose animation is `None`, opens as before.

The menus, combo boxes and tool bars of the themes take their animation from `SystemParameters.MenuPopupAnimationKey`, `ComboBoxPopupAnimationKey` and the other keys through dynamic resources, so they now animate when their popups are transparent.

Closing and coercion, as in WPF 11.0.0 `Popup.HideWindow` and `SetupAnimations(false)`:

- `PopupAnimation` is coerced to `None` while `AllowsTransparency` is false, and coerced again when `AllowsTransparency` changes, so the value set earlier comes back when the popup becomes transparent.
- Closing a transparent popup with `Fade` runs the fade from 1 to 0 over 150 ms on the root of the surface (WPF `SetupAnimations(false)`). `IsOpen` is false at once and the root no longer takes pointer input, but the surface stays until the fade ends; then it is hidden. `Slide` and `Scroll` do not animate on close (WPF translates only when showing), and a popup that is not transparent or has no animation closes at once, as before.
- Opening the popup again during the fade ends it first (the surface is hidden), then opens a new surface. Closing the owner window during the fade ends it at once.

Deviation: WPF raises `Closed` when the surface is destroyed, after the fade (from a timer at input priority, also when nothing animates). RPF raises `Closed` when the popup closes, at the start of the fade, as it always did, because `MenuItem`, `ContextMenu`, `ComboBox`, `DatePicker` and `ToolTip` take their state from it and the themes give all of their popups a fade; delaying it left submenus open for 150 ms in the menu logic and made a submenu open in a window that was about to close. The side from which a slide or scroll enters is taken from where the placed popup lies relative to its target; WPF takes it from the corner of the child that is attached to the target, which agrees for the standard placements.

Verified on Linux. Not verified on Windows or macOS.

## SoundPlayerAction

`SoundPlayerAction` plays its `Source` when its trigger fires, and `Dispose` stops it. The sound is held by a `MediaPlayer`, so it is opened and played by the media provider registered with `RPF.Media.MediaServices.Provider` (the framework does not depend on a backend). A relative `Source` is resolved against the base URI of the application. Changing `Source` releases the sound that was held and opens the new one; a trigger that fires while the sound is still opening plays it as soon as it is open; a trigger that fires again plays it from the beginning. With no provider registered the open fails inside the media player and nothing is played, as before.

Not verified: what the provider does with a given URI scheme; the provider decides which locations (file, pack, HTTP) it opens, and the FFmpeg provider's decoding of short effects was not played through a real audio device here.

Verified on Linux with a recording provider. Not verified on Windows or macOS.

## Image.ImageFailed and BitmapImage

`Image.ImageFailed` is raised, and the source is removed, when the source of the image fails: `BitmapSource.DownloadFailed` (a download that fails), `BitmapSource.DecodeFailed`, or a size that cannot be read when the image is measured or drawn. The image listens to the bitmap without being kept alive by it, and measures and draws again when a download completes.

`BitmapImage` now raises `DecodeFailed`, as WPF does, when data of a known container format (PNG, JPEG, BMP, GIF, TIFF, ICO, JPEG XR) cannot be decoded: `EndInit` no longer throws; the image is a one pixel transparent image and the event is raised once initialization is complete (also from a `DelayCreation` image when it is first used). `BitmapCacheOption.None` defers decoding in WPF and keeps the old behaviour here (the decoder's exception). Data of no known format still throws from `EndInit`.

The decode options that WPF passes to the decoder: `DecodePixelWidth`, `DecodePixelHeight`, `Rotation` and `SourceRect` are applied to the decoded bitmap, and `CreateOptions` is passed to the decoder (`DelayCreation`, `PreservePixelFormat` are honoured; see [bitmap-decoder-options.md](bitmap-decoder-options.md)). `CacheOption` and `UriCachePolicy` have no observable effect, because every decoded image is an independent snapshot (`OnLoad` already releases the stream) and RPF has no network cache; `IgnoreImageCache` has no effect because there is no image cache, and `IgnoreColorProfile` has none because RPF never applies a color profile while decoding.

Verified on Linux. Not verified on Windows or macOS.

## Stroke widening

`Geometry.GetWidenedPathGeometry`, `StrokeContains`, `StrokeContainsWithDetail`, `GetRenderBounds(pen)` and the hit testing of stroked shapes now follow the whole pen:

- caps at open ends: `Flat`, `Square`, `Round`, `Triangle`, separately for `StartLineCap` and `EndLineCap`;
- joins: `Miter`, `Bevel` and `Round`, with the miter limit rule (a miter longer than `MiterLimit` times the thickness is cut to a bevel; the limit is at least one);
- dashes: `DashStyle.Dashes` in units of the thickness (an odd number of entries repeats the pattern so that dashes and gaps alternate), `DashStyle.Offset`, and `DashCap` at both ends of every dash (the default `DashCap` is `Square`, as in WPF, so a cap lengthens each dash by half the thickness at both ends and a gap that is not wider than the thickness closes); entries of zero length make dots with round or square caps; a closed figure is dashed round its whole outline from its first point.

The widening is the union of a rectangle for every line, a wedge for every join and a cap for every open end, of the flattened path, so it is exact within the flattening tolerance (round caps and joins deviate from the circle by at most 0.005 units).

What the renderer draws: the Skia renderer sets the thickness, join, miter limit and cap of the pen on its stroke paint, and draws a pen that Skia cannot stroke itself (any dashed pen, a triangle cap, or start and end caps that differ, because Skia has one cap per paint and no triangle cap) by filling the outline that `GetWidenedPathGeometry` returns, so that what is drawn is what is hit tested. In the widening a dashed line uses `DashCap` for the ends of every dash, including the ends of the line, and ignores `StartLineCap` and `EndLineCap` there. This choice is not verified against the native widening of WPF, whose source is not available.

Verified on Linux. Not verified on Windows or macOS.

## MessageBox on macOS

`MessageBox.Show` no longer throws on macOS. The framework asks `PresentationRuntime.MessageBoxService` (a new RPF extension, `RPF.Presentation.IMessageBoxService`, installed by the macOS host next to the folder dialog service) when neither the Win32 nor the GTK message box applies. The macOS host shows an `NSAlert`:

- the icon selects the alert style (`Error` is critical, `Warning` is a warning, everything else is informational, because an alert has no question or empty icon); the caption is the bold text and the message the text under it;
- the buttons read from left to right as on Windows (an alert puts its first button on the right, so they are added in reverse); `defaultResult` answers Return and the button Windows reports for the close box answers Escape;
- with an owner the alert is a sheet of the owner's window; without one it is application modal, and the dispatcher keeps running while it is up, as it does for the folder dialog;
- `MessageBoxOptions` have no effect: a Cocoa alert follows the language of the system and has no right-aligned or service-notification mode.

The mapping is a pure class (`MacMessageBoxPlan`) that is unit tested on every platform. The AppKit code compiles against the macOS reference assemblies (checked here with the macOS compile check; only the CA1416 platform-compatibility warnings remain), but it cannot be run here: it was not run on macOS.

Verified on Linux (mapping tests, compile check). Not verified on Windows or macOS.

## Events that nothing raised

- `Application.SessionEnding`: `PresentationRuntime.NotifySessionEnding(reason)` (an RPF extension for platform hosts) raises the event, shuts the application down when no handler cancels, and returns false when a handler canceled. The Windows host calls it for `WM_QUERYENDSESSION` (once for all windows) and answers the message with the result. On Linux and the other Unix desktops, where the login manager ends a session with `SIGHUP` (logoff) and `SIGTERM` (shutdown), the framework takes those two signals while the application has a `SessionEnding` handler: it asks the handlers on the dispatcher, cancels the signal so that the process is not ended by it, and shuts the application down unless a handler canceled; an application that does not answer within ten seconds is left to the default action of the signal. The signal path was not exercised by an automated test (a test that sends `SIGTERM` to the test host would end it if the handler were not registered); it was reviewed only. macOS reports the end of a session through Apple events, not signals, and no Apple event hook was added; X11 and Wayland session managers other than the signals above are not used.
- `Window.DpiChanged` and `Image.DpiChanged`: a window now reports the scale of the output it is shown on to its visual tree (`VisualTreeHelper.SetRootDpi`) each time its geometry is sampled, so `Visual.OnDpiChanged`, `VisualTreeHelper.GetDpi`, the window event and the image event follow a move to an output of another scale. A window that starts on an output whose scale is not 1 raises `DpiChanged` once when its first geometry is sampled (WPF sets the first scale silently). An image reports the scale it starts with on its first measure, as WPF does.
- `InputManager.HitTestInvalidatedAsync`: raised at input priority, once for any number of changes, after layout that changed content and after a change of `IsVisible` or `IsHitTestVisible` of an element, as WPF does.
- `MediaPlayer.ScriptCommand` (and the `MediaElement` relay) is not available: the FFmpeg provider does not read script command or caption tracks of a container, so nothing raises it.
- `PixelShader.InvalidPixelShaderEncountered` is left to the work on shaders.

Verified on Linux. Not verified on Windows or macOS.
