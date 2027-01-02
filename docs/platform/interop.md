# Windows interop

[Docs](../README.md) > [Platforms](README.md) > Windows interop

**In one line:** interop lets your app work with native windows, handles and messages from the operating system.

**Interop**, short for interoperation, means working with something outside your own .NET code, such as a window created by another library. The types for this are in the `System.Windows.Interop` namespace. Most apps never need them, so treat this as an advanced page.

> [!TIP]
> **Interop ties you to one system.** Use a WPF control or your own [drawing](../graphics/drawings-and-visuals.md) where you can.

## Get a window handle

The operating system gives every window a number, called its **window handle**, and native functions use it to say which window they mean. On Windows this handle is called an `HWND`. `WindowInteropHelper` gets it for you.

```csharp
using System.Windows.Interop;

var handle = new WindowInteropHelper(this).EnsureHandle();
if (OperatingSystem.IsWindows())
{
    // Only here is the handle an HWND.
}
```

With `WindowsWpf`, you get Microsoft's behavior. The rest of this page is about `Portable`.

| System | What the handle is |
| --- | --- |
| Windows | An `HWND`. |
| macOS | A pointer to the AppKit window. |
| Linux (Wayland) | The ID number of a Wayland surface. It is not usable by other programs or libraries as a window. |

> [!WARNING]
> **Watch out: a handle is only an `HWND` on Windows.** Check the operating system before you pass a handle to any native function.

## Which types are still worth using

| Type | Today |
| --- | --- |
| `HwndHost` | Still the WPF way to host a native window. |
| `WindowsFormsHost` | Puts a Windows Forms control inside your UI, as a bridge for old controls. Not part of RPF: only `WindowsWpf` has it. |
| `ActiveXHost` | For ActiveX. Do not use it in new work. |
| `D3DImage` | Takes Direct3D 9 surfaces. To show pixels you made yourself, use [`WriteableBitmap`](../graphics/images-and-bitmaps.md). |

These names come from three Windows technologies:

- **COM** (Component Object Model) lets your code use an object that another program or library provides, even one written in another language. Both sides agree on a list of methods, called an interface.
- **ActiveX** is an old way to share ready-made controls between programs. It is built on COM.
- **Direct3D** is how Windows programs ask the graphics processor to draw. Version 9 is an old one.

## What each type does on each system

> [!IMPORTANT]
> **Limit: `WindowsFormsHost` is not part of RPF.** It needs `WindowsWpf`. The portable backend warns `RPF0002` if `UseWindowsForms` is on.

| Type | On Windows | On Linux and macOS |
| --- | --- | --- |
| `WindowInteropHelper` | Window and owner handles. | Handles with the meanings above. |
| `HwndSource` | Hosts WPF content in a native window. Message hooks work. | Creates a window for content. Hooks are kept but never called. |
| `HwndTarget` | The drawing target of a window. | The same, with fewer window features. |
| `HwndHost` | Puts a child window inside your UI. | Your child must be an `NSView` on macOS, or an RPF surface on Linux. |
| `ActiveXHost` | Hosts an ActiveX control. | Throws `PlatformNotSupportedException` when it builds. |
| `D3DImage` | Shows a Direct3D 9 surface. | `SetBackBuffer` with a surface throws `PlatformNotSupportedException`. |
| `Imaging` | Makes bitmaps from handles and memory. | `HBITMAP` and `HICON` methods throw `PlatformNotSupportedException`. |
| `InteropBitmap` | A bitmap over shared memory. | Takes a file descriptor instead of a Windows section handle. |
| `CursorInteropHelper` | Makes a cursor from a handle. | macOS takes an AppKit cursor. Linux throws `PlatformNotSupportedException`. |
| `BrowserInteropHelper` | Reports that the app is not hosted in a browser. | The same. |
| `ComponentDispatcher` | Message loop events. | See below. |
| `IKeyboardInputSink`, `IKeyboardInputSite` | Keyboard sharing with a hosted window. | Present. Windows messages do not arrive. |

## Host a native child window

Sometimes you need to show something that another library draws, such as a native map or video view. `HwndHost` gives it a place inside your UI. You override `BuildWindowCore` to create the child window and `DestroyWindowCore` to remove it.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    connect(["1. HwndHost joins a window"]):::neutral
    build(["2. BuildWindowCore creates your child window"]):::model
    move(["3. RPF moves the child to follow the element"]):::view
    destroy(["4. DestroyWindowCore removes it when the host leaves or is disposed"]):::neutral
    connect --> build
    build --> move
    move --> destroy
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

| System | What `BuildWindowCore` returns |
| --- | --- |
| Windows | A child window handle. |
| macOS | An `NSView` pointer. |
| Linux | A surface from `RPF.Platform.Linux.WaylandChildSurfaces`. |

> [!WARNING]
> **Watch out: a hosted child draws on top of your window.** Your RPF content cannot appear over it, even a menu or label inside the same window area.

On macOS, AppKit sends the mouse and the keyboard to the hosted view: clicks on its visible part, and keys while it has the keyboard focus. Your elements do not raise events for that input. A part that `ClipToBounds` hides does not take clicks.

On Linux, your code draws pixels into the surface. Wayland does not let you adopt a window of another program.

```csharp
#if RPF_PORTABLE
var surface = RPF.Platform.Linux.WaylandChildSurfaces.CreateSurface();
RPF.Platform.Linux.WaylandChildSurfaces.SetContent(surface, bgra, width, height);
#endif
```

`bgra` is a byte array of pixels in blue, green, red, alpha order.

## Use ComponentDispatcher

A UI thread spends its life in a message loop: it takes the next input or event from a queue, handles it, and repeats. `ComponentDispatcher` lets you hook into that loop.

`ThreadIdle` is raised on every system when the UI thread has no more work. This example observes it to refresh command states.

```csharp
using ReactiveUI.Primitives;
using System.Windows.Interop;

IDisposable idle = ComponentDispatcher.ObserveThreadIdle()
    .Subscribe(static _ => CommandManager.InvalidateRequerySuggested());
Closed += (_, _) => idle.Dispose();
```

| Member | Portable behavior |
| --- | --- |
| `ThreadIdle` | Raised on every system. |
| `PushModal`, `PopModal`, `IsThreadModal` | Track whether the thread is in a modal state, such as a dialog. |
| `ThreadFilterMessage`, `ThreadPreprocessMessage` | Raised for Windows messages. Linux and macOS have none. |

## Keep platform code separate

Put interop code behind an interface, with one version per system. [Windows](windows.md) shows the pattern.

## Limits

- `HwndSource` message hooks do not run outside Windows.
- On macOS, a child `HwndSource` is a window above its parent. RPF keeps it in place and hides the part outside the parent.
- Portable interop is newer than Microsoft's. Test native hosting on each system you ship to.
- On Wayland, a child surface takes no pointer or keyboard input of its own. Input goes to the window.

## Go deeper

### How it works

`WindowInteropHelper.EnsureHandle` creates the native window if the `Window` has none yet, then returns its handle. You can call it before the window is shown.

`HwndHost` creates its child when it is connected to a window. It calls `BuildWindowCore` with the parent handle, checks the result, then moves the child to follow the element. It calls `DestroyWindowCore` when the host is disposed or leaves the window.

The type rows are in the [PresentationFramework reference](../reference/presentation-framework-other-namespaces.md) and [PresentationCore reference](../reference/presentation-core-other-namespaces.md).

### Every option

| Member | Effect |
| --- | --- |
| `WindowInteropHelper.Owner` | Gets or sets the owner window handle. |
| `HwndSource.AddHook` | Adds a message hook. It runs for Windows messages only. |
| `HwndSource.UsesPerPixelOpacity` | Tells whether the window blends each pixel with what is behind it. |
| `ComponentDispatcher.CurrentKeyboardMessage` | The keyboard message being processed. |
| `ComponentDispatcher.RaiseIdle`, `RaiseThreadMessage` | Let your own message loop report idle time and messages. |

### Exceptions and edge cases

| Call or condition | Result |
| --- | --- |
| `BuildWindowCore` returns no window | `InvalidOperationException`. |
| The returned window is not a child of the given parent | `InvalidOperationException`. |
| `ActiveXHost` on Windows from a thread that is not STA | `ThreadStateException`. |
| `ActiveXHost` with no ActiveX support | `PlatformNotSupportedException`. |
| `D3DImage` back buffer changes without `Lock` | `InvalidOperationException`. |
| `CursorInteropHelper.Create` with an unreadable handle | `ArgumentException`. |
| Registering the same keyboard sink twice | `ArgumentException`. |

### Threading

`ComponentDispatcher` keeps its events and modal count per thread. A handler you add on one thread does not hear another thread's loop. Add and remove it on the same thread.

### Extend or replace it

Derive from `HwndHost` and override `BuildWindowCore` and `DestroyWindowCore`. Override `Dispose(bool)` to release your own resources.

### Differences from WPF

- Message hooks and Windows thread messages never arrive on Linux or macOS.
- On Wayland, a child surface is a subsurface above the window. It takes no input of its own.
- `ActiveXHost` and `D3DImage` surfaces do not work outside Windows.

### Source

- `src/RPF.PresentationFramework/Interop/HwndHost.cs` and `HwndHost.Window.cs`
- `src/RPF.PresentationFramework/WindowInteropHelper.cs`
- `src/RPF.PresentationCore/Interop/HwndSource.cs`
- `src/RPF.WindowsBase/Interop/ComponentDispatcher.cs`
- `src/RPF.Platform.Linux/WaylandChildSurfaces.cs`

## See also

- [Windows](windows.md)
- [Precompiled WPF assemblies](precompiled-wpf-assemblies.md)
