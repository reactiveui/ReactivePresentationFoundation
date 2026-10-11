# SplashScreen and the window icon

## SplashScreen

`SplashScreen(string)`, `SplashScreen(Assembly, string)`, `Show(bool)`, `Show(bool, bool)` and `Close(TimeSpan)` follow WPF
(`WindowsBase/System/Windows/SplashScreen.cs`). The image is read from the `<assembly>.g.resources` of the assembly by the lower-case
resource name, then by its resource identifier. `Show(true)` queues the close at `DispatcherPriority.Loaded` with the 0.3 second
fade. `Close(duration)` lowers the opacity of the window over the duration and closes it, and closes at once for a zero or negative
duration.

WindowsBase cannot reference the layers that decode and show images, so `SplashScreen` shows its image through the internal
`SplashScreenPresentation.Presenter` seam. `PresentationRuntime` (RPF.PresentationFramework) installs the portable presenter in its
static constructor. The platform bootstrap touches `PresentationRuntime` before any application exists, so `SplashScreen.Show` works
before the `Application` is created, as it does in WPF.

The portable presenter decodes the image through the registered `ImageServices.Decoder` and shows it in a borderless `Window` with
`AllowsTransparency`, `ShowInTaskbar = false`, `ShowActivated = false`, `Topmost` as requested, `WindowStartupLocation.CenterScreen` and
`SizeToContent.WidthAndHeight`. The window is as large as the image has pixels, so the size in device-independent units is the pixel
size divided by the display scale that the platform bootstrap publishes (WPF sizes the window in pixels). The fade changes the opacity
of the image element. The presenter is the same on Windows, Linux and macOS; no native layered window is used, because the portable
window already shows per-pixel alpha where the platform backend supports `AllowsTransparency`.

Differences from WPF:

- On Wayland the compositor places the window; `CenterScreen` is a request and a compositor may ignore it.
- `TryActivate` reports whether the window is visible. WPF reports whether the application is in the foreground and skips the fade
  when it is not; the portable window fades in every case.
- The build action is an RPF design, because the portable SDK produces no `<assembly>.g.resources` set. A `<SplashScreen Include="Images\Splash.png" />`
  item of an executable project is embedded as the manifest resource `<assembly>.splash.images/splash.png`, and the first item is recorded as
  `AssemblyMetadata("RPF.SplashScreen", "images/splash.png")`. `SplashScreen` reads that manifest resource before the generated
  resources, and the generated bootstrap shows the recorded image with `Show(true)` right after the platform is installed and before the
  `Application` is created. WPF instead adds the call to the generated `Main`; the result is the same, and a project can still call
  `new SplashScreen("splash.png").Show(true)` itself. The evaluation is tested; no application was built and run with the item.

## Window icon on Wayland

`Window.Icon` reaches the Wayland backend through the optional `INativeWindowIconBackend`. `WaylandNativeWindowBackend` implements it
with the staging protocol `xdg-toplevel-icon-v1`:

- The `xdg_toplevel_icon_manager_v1` global is bound the first time an icon is set, and only when the compositor advertises it. One
  round trip delivers the `icon_size` events.
- The icon image is drawn into one square buffer for each announced size (at most eight, each at most 512 pixels; one buffer of the
  image side when the compositor announced none). The image keeps its proportions and is centered, the rest is transparent, and the
  pixels are premultiplied ARGB (`wl_shm` format `argb8888`). The buffers share one memory file and are attached with
  `xdg_toplevel_icon_v1.add_buffer` at scale one.
- `xdg_toplevel_icon_manager_v1.set_icon` gives the icon to the toplevel and the icon object is destroyed; the buffers stay alive
  until the icon is replaced, cleared (`Icon = null`) or the window closes.
- Without the global the icon request is a silent no-op: no request is sent and the window reports that no icon is shown.
- `SetIconPath` (used by the Windows backend to take the icon of the executable) decodes a PNG or ICO file through the registered
  image decoder and sets it the same way. A decoder returns one frame of an ICO file, which is then scaled to the announced sizes.

## Windows and macOS

- Windows: `Window.Icon` is converted to a straight-alpha 32-bit icon and sent with `WM_SETICON` for the big and the small icon;
  without an icon set, the icon of the executable is used. Both paths are compiled and not run.
- macOS: `Window.Icon` sets the application (dock) icon, since AppKit has no per-window title bar icon; `SetIconPath` is not used
  there. Compiled and not run.

Verified on Linux. Not verified on Windows or macOS.
