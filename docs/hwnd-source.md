# HwndSource and HwndTarget

`System.Windows.Interop.HwndSource` hosts WPF content in a native window. In RPF it has two forms.

## A shown window

The presentation source of a shown `Window` is an `HwndSource`.

- `Handle` is the native window handle of the window (the HWND on Windows, the NSWindow pointer on macOS, the `wl_surface` object id on Wayland). It is zero until the window is open.
- `RootVisual` is the `Window`.
- `CompositionTarget` is an `HwndTarget`.
- `HwndSource.FromVisual` and `HwndSource.FromHwnd` find it.
- `AddHook` and `RemoveHook` receive window messages on Windows before RPF handles them.

## A source that creates its own window

`new HwndSource(HwndSourceParameters)` and the other constructors create a native window and present `RootVisual` in it with the Skia renderer.

| Part | Windows | macOS | Wayland |
| --- | --- | --- | --- |
| Window | `CreateWindowEx` with the class style, style, extended style, position, size, name and parent | An `NSWindow`, or a borderless child window attached to the parent window | An `xdg_toplevel` |
| Window messages | Yes, through the window procedure | No | No |
| Child (`WS_CHILD`) | A child window | A child `NSWindow` (not an `NSView`) | A `wl_subsurface` of the parent window, when the compositor has `wl_subcompositor` (the parent handle is the `wl_surface` object id that `Handle` returns); otherwise no window is created |
| Position | Honoured | Honoured | A top-level window: ignored, the compositor places it. A child: `wl_subsurface.set_position` in the logical units of the parent, from the parameters and again when an `HwndHost` sets the bounds of the child |
| Title bar, sizing border | `WS_CAPTION`, `WS_THICKFRAME`, `WS_MINIMIZEBOX` | Mapped to the Cocoa window style and resize mode | `WS_THICKFRAME` decides whether the compositor may resize |

The source honours `SizeToContent` (it is `WidthAndHeight` when the parameters give no size; `AutoResized` and `SizeToContentChanged` are raised), `UsesPerPixelOpacity` (adds `WS_EX_LAYERED`), `AdjustSizingForNonClientArea`, `RestoreFocusMode`, `AcquireHwndFocusInMenuMode`, `DpiChanged` and the keyboard sinks. `Dispose` destroys the window and raises `Disposed`; destroying the window disposes the source.

Native source windows are pumped by `Application.PumpWindows`.

## Hooks

Hooks are called last added first. The hooks of `HwndSourceParameters.HwndSourceHook` are called after the hooks added with `AddHook`, in the order of their invocation list, as in WPF. A hook that sets `handled` ends the chain, and its return value is the result of the message. `RemoveHook` removes the last occurrence of a hook.

On macOS and Wayland there are no window messages. The hooks are kept and never called.

## HwndTarget

`HwndTarget` is the composition target of the window: `RootVisual`, `BackgroundColor`, `RenderMode` (software only or GPU), `UsesPerPixelOpacity`, and `TransformToDevice` and `TransformFromDevice` from the window resolution. The transforms follow `WM_DPICHANGED` on Windows and the output scale elsewhere.

## RPF additions

Core cannot reference the platform assembly, so the window of a source is reached through these public interfaces in `RPF.Presentation`: `IHwndSourceWindow`, `IHwndSourceWindowClient`, `IHwndSourceWindowFactory`, `HwndSourceRuntime` and `IHwndMessageHookWindowHost`. The platform bootstrap installs the factory. They are additive and not part of WPF.

## Known gaps

- A `HwndSource` can be the parent of an `HwndHost`: the `HwndSource.NativeWindow` of the source (internal) is a child window host when its backend supports child windows, and the host builds its window under it.
- A Wayland child source takes pointer input on its own surface and presents without waiting for its parent (`wl_subsurface.set_desync`), at the scale of the parent (the fractional scale when the compositor offers it). Wayland gives the keyboard focus to the top-level window, never to a subsurface, so the keys of a child source arrive at the parent window and are not forwarded; a child cannot be shown or hidden alone, and cannot be attached to another parent than the one it was created for. A subsurface cannot be the owner of a popup.
- macOS child windows are `NSWindow`s, so they can leave the bounds of the parent.

Verified on Linux. Not verified on Windows or macOS.
