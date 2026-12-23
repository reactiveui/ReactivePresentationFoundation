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
| Child (`WS_CHILD`) | A child window | A child `NSWindow` (not an `NSView`) | A `wl_subsurface` of the parent window, when the compositor has `wl_subcompositor` (the parent handle is the `wl_surface` object id that `Handle` returns); otherwise no window is created. Hidden when `WS_VISIBLE` is not set |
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
- A Wayland child source takes pointer input on its own surface and presents without waiting for its parent (`wl_subsurface.set_desync`), at the scale of the parent (the fractional scale when the compositor offers it).
  - **Show and hide.** A child created without `WS_VISIBLE` is hidden, and an `HwndHost` shows or hides it (`SetChildVisible`). Hiding attaches no buffer and commits the surface, so the compositor unmaps it; the window stays open. The last frame shown before hiding, or a newer frame presented or committed while it is hidden, is kept, and showing the window shows it again. A shared memory frame is kept as a copy. A buffer committed through `WaylandWindow.CommitFrame` (the GPU path) is kept as it is and attached again: its owner is not told that the compositor released it while it is kept, so it does not draw into it, and it is told once a newer frame replaces it. A kept buffer that its owner destroyed meanwhile (a resize of the GPU frames) is not shown; the next frame shows the window.
  - **Reattach.** A `wl_subsurface` has no request that changes its parent, so `AttachChild` to another window destroys the `wl_subsurface` and creates a new one for the new parent at the same position, and `DetachChild` destroys it and leaves the surface open and unmapped. A window cannot become a child of itself or of its own child.
  - **Keyboard focus.** Wayland gives the keyboard focus to the top-level window only. `FocusChild` makes the child the keyboard delegate of its parent: the keys, the key repeat and the keyboard leave of the parent go to the child, and the child reports itself active while its parent is. The text input of the parent is redirected to the child: with `zwp_text_input_v3` the state and the notifications of the child surface stand in for those of the parent, and with IBus the key filter is told about the redirect, so the input context serves the child surface and the keys that IBus does not use go to the child. The window of a source reads the input method notifications of its surface on each pump and routes the preedit, commit and delete-surrounding notifications to the focused element of its content, and it is the input method host (`ITextInputWindowHost`) of the `TextBox` and `RichTextBox` in its content, so composition works in a child source as in a top-level window. A disabled child (`SetChildEnabled`) takes no input and does not hold the focus.
  - **Popups.** A popup anchored to a child source is an `xdg_popup` of the top-level window that carries the subsurface, because only an `xdg_surface` can have a popup. Its rectangle is moved by the position of the subsurface (nested subsurfaces add up), and the owner of the popup on the wire is that top-level window. A detached subsurface carries no popup.
- macOS child windows are `NSWindow`s, so they can leave the bounds of the parent. A default coordinate now means zero on that axis relative to the parent client area. It no longer bypasses attachment to the parent. Top-level default placement remains under AppKit control.

Verified on Linux. Not verified on Windows or macOS.

## Child attachment verification

MacWindowNativeTests creates hidden parent and child windows and checks AppKit ownership and borderless chrome for explicit, mixed and default coordinates. The companion input-source test posts a process-local keyboard selection notification and checks TIS readback and observer disposal without changing the keyboard selection. Both require a macOS host. These tests cannot establish NSView clipping or IME mode parity.

ChildWindowBenchmarks.CreateChild covers creation, attachment and disposal through the AppKit main thread for default and explicit positions. No Mac was available for local paired timing or CPU and GC traces. No performance conclusion is available.
