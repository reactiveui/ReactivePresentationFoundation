# RPF.Core, RPF.Platform and RPF.Viewport

[Docs](../README.md) > [API reference](README.md) > RPF.Core, RPF.Platform and RPF.Viewport

These namespaces are RPF additions that WPF does not have. `RPF.Core` holds observable values and the run-time half of compiled bindings. `RPF.Platform` connects RPF windows to the operating system. `RPF.Viewport` draws 3D scenes. Most apps never name these types, because the SDK sets them up for you. For members that follow a naming pattern, see [member conventions](member-conventions.md).

## Observable values (`RPF.Core`)

[Reactive property store](../reactive/reactive-property-store.md) teaches these types.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `ReactivePropertyStore` | class | Holds named values that you can observe, without a control. | `GetValue`, `SetValue`, `ClearValue`, `HasLocalValue`, `ObserveValue`, `ObserveChanges` |
| `ReactiveProperty<T>` | class | A key that names one value, with a default and an optional check. | `Name`, `DefaultValue` |
| `ReactivePropertyChange<T>` | struct | One change of a value. | `Property`, `OldValue`, `NewValue` |

<details>
<summary><code>ReactivePropertyStore</code> and <code>ReactiveProperty&lt;T&gt;</code> members that throw</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `ReactiveProperty<T>` | constructor | `(string name, T defaultValue)`<br>`(string name, T defaultValue, Func<T, bool>? validate)` | Creates a key. Throws `ArgumentException` for a blank name or a default that fails the check. |
| `VerifyAccess` | method | `()` → `void` | Throws `InvalidOperationException` on any thread but the one that created the store. |
| `GetValue` | method | `(ReactiveProperty<T> property)` → `T` | Reads a value. Throws `InvalidOperationException` off the store's thread. |
| `SetValue` | method | `(ReactiveProperty<T> property, T value)` → `void` | Stores a value. Throws `InvalidOperationException` off the store's thread. |
| `ClearValue` | method | `(ReactiveProperty<T> property)` → `void` | Removes the stored value. Throws `InvalidOperationException` off the store's thread. |
| `HasLocalValue` | method | `(ReactiveProperty<T> property)` → `bool` | Whether a value is stored. Throws `InvalidOperationException` off the store's thread. |
| `ObserveValue` | method | `(ReactiveProperty<T> property)` → `IObservable<T>` | Watches a value. Throws `InvalidOperationException` off the store's thread. |

</details>

> [!WARNING]
> **Watch out: not the ReactiveUI type.** `ReactiveProperty<T>` here is only a key for the store. It is not the `ReactiveProperty` from the ReactiveUI libraries.

## Compiled bindings (`RPF.Core.CompiledBindings`)

You write a compiled binding as `{x:Bind ...}`. [Compiled bindings](../data/compiled-bindings.md) teaches it. The build writes code that uses these types. You use only `CompiledBindingValue` and `CompiledBindingObserver` when you [create one in C#](../data/compiled-bindings.md#extend-or-replace-it).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `CompiledBindingValue` | class | Wraps a value that was read successfully. | `From` |
| `CompiledBindingValue<T>` | struct | A value, or no value when the path cannot be read. A `null` value still counts as a value. | `HasValue`, `Value` |
| `CompiledBindingObserver` | class | Watches the objects along a path for changes. | `Observe`, `Dispose` |
| `ICompiledBindingSource<T>` | interface | Reads, writes and watches the source of one binding. | `SetSource`, `TryGetValue`, `TrySetValue`, `Changed` |
| `DelegateCompiledBindingSource<TSource, TValue>` | class | A source built from three functions: read, write and watch. | `SetSource`, `TryGetValue`, `TrySetValue` |
| `CompiledBindingController<T>` | class | Moves values between a source and a screen property. | `SetSource`, `TargetChanged`, `UpdateSource`, `UpdateTarget`, `Suspend`, `Resume`, `IsDirty`, `WritesSource` (`bool`, `true` when the direction writes back to the source) |
| `CompiledBindingDirection` | enum | Which way values move. | Values: `OneWay`, `TwoWay`, `OneTime`, `OneWayToSource` |
| `CompiledBindingUpdateTrigger` | enum | When a screen edit is saved to the source. | Values: `PropertyChanged`, `LostFocus`, `Explicit` |
| `CompiledBindingConversion` | class | Converts simple values between types without reflection. | `TryConvert` |

<details>
<summary>Compiled binding members that throw</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `CompiledBindingController<T>.SetSource` | method | `(object? root)` → `void` | Changes the source object. Throws `InvalidOperationException` when the source keeps changing during the transfer. |
| `CompiledBindingController<T>.Resume` | method | `(object? root)` → `void` | Starts again after `Suspend`. Throws `InvalidOperationException` when the source keeps changing during the transfer. |
| `CompiledBindingController<T>.UpdateTarget` | method | `()` → `void` | Reads the source again. Throws `InvalidOperationException` when the source keeps changing during the transfer. |
| `CompiledBindingController<T>.UpdateSource` | method | `()` → `void` | Writes the screen value back. Throws `InvalidOperationException` when the source keeps changing during the read that follows. |
| `CompiledBindingController<T>.TargetChanged` | method | `()` → `void` | Reports a screen edit. Throws `InvalidOperationException` when it writes back and the source keeps changing. |
| `CompiledBindingController<T>.LostFocus` | method | `()` → `void` | Writes a waiting edit on focus loss. Throws `InvalidOperationException` when the source keeps changing. |
| `DelegateCompiledBindingSource<TSource, TValue>.SetSource` | method | `(object? root)` → `void` | Watches a new source. Throws `ObjectDisposedException` after `Dispose`. |
| `DelegateCompiledBindingSource<TSource, TValue>.TryGetValue` | method | `(out TValue value)` → `bool` | Reads the value. Throws `ObjectDisposedException` after `Dispose`. |
| `DelegateCompiledBindingSource<TSource, TValue>.TrySetValue` | method | `(TValue value)` → `bool` | Writes the value. Throws `ObjectDisposedException` after `Dispose`. |

</details>

## Platform setup (`RPF.Platform`)

These types connect RPF to one operating system for windows, input and the clipboard. The SDK installs them when your app starts. See [backends and platforms](../getting-started/backends-and-platforms.md). Call these yourself only if you start an app without the SDK.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `PlatformBootstrap` | class | Installs the Windows or macOS backend for the current system. | `TryInitialize` |
| `PlatformWpfWindow` | class | The native window that hosts one RPF window or popup. RPF creates it. | `Show`, `Pump`, `Invalidate`, `ConfigurePopup`, `WorkArea`, `PresentedFrames` |
| `PlatformClipboardBackend` | class | Moves clipboard data to and from the operating system. | `GetDataObject`, `SetDataObject`, `Clear` |
| `WindowsWpfBootstrap` | class | Installs the Windows services: windows, clipboard, spell check and accessibility. | `Initialize` |
| `MacWpfBootstrap` | class | Installs the macOS services. It exists only in the `-macos` builds. | `Initialize` |

<details>
<summary><code>PlatformWpfWindow</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `ClientOrigin` | property | `Point (get only)` | Where the client area starts, in screen units. It is `(0,0)` on a backend that places popups relative to their owner. Another thread throws `InvalidOperationException`. It throws `ObjectDisposedException` after `Dispose`, and `PlatformNotSupportedException` when the backend has no screen positions. |
| `CoordinateSpace` | property | `PopupCoordinateSpace (get only)` | `Screen` when popup positions are desktop positions, `OwnerClient` when they are relative to the owner window. Throws `InvalidOperationException` off the window's thread. |
| `IsOpen` | property | `bool (get only)` | `true` while the native window exists. The default is `false`. |
| `PresentedFrames` | property | `long (get only)` | The number of frames the window has put on screen. The default is `0`. |
| `Topmost` | property | `bool` | Keeps the window above other windows. The default is `false`. The setter throws `InvalidOperationException` off the window's thread. |
| `WorkArea` | property | `Rect (get only)` | The screen area of the monitor without taskbars. Throws `PlatformNotSupportedException` when `CoordinateSpace` is `OwnerClient`, and `ObjectDisposedException` after `Dispose`. Another thread throws `InvalidOperationException`. |
| `ConfigurePopup` | method | `(Rect bounds, bool activate) → void` | Places a popup and chooses whether it takes focus. Throws `PlatformNotSupportedException` when the backend cannot show or place the popup, `ArgumentOutOfRangeException` for bad bounds, and `ObjectDisposedException` after `Dispose`. Another thread throws `InvalidOperationException`. |
| `Dispose` | method | `() → void` | Closes the native window. Call it on the window's thread, or it throws `InvalidOperationException`. |
| `Invalidate` | method | `() → void` | Asks for the window to be drawn again. Throws `InvalidOperationException` off the window's thread. |
| `Pump` | method | `() → void` | Handles the waiting operating system messages and draws if needed. Throws `InvalidOperationException` off the window's thread. |
| `Show` | method | `() → void` | Creates and shows the native window. Throws `ObjectDisposedException` after `Dispose`, and `InvalidOperationException` off the window's thread. For a popup, it throws `ArgumentOutOfRangeException` for bad bounds and `PlatformNotSupportedException` when the backend cannot create it. |

</details>

<details>
<summary><code>PlatformClipboardBackend</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `GetDataObject` | method | `()` → `IDataObject` | Reads the clipboard. Throws `InvalidDataException` for a damaged packet, `InvalidOperationException` when the system call fails, and `PlatformNotSupportedException` when the system cannot keep clipboard data. |
| `SetDataObject` | method | `(IDataObject data, bool copy)` → `void` | Writes the clipboard. Throws `InvalidOperationException` when the system call fails, and `PlatformNotSupportedException` when `copy` cannot be kept after the app exits. |
| `Clear` | method | `()` → `void` | Empties the clipboard. Throws `InvalidOperationException` when the system call fails, and `PlatformNotSupportedException` when the system cannot keep clipboard data. |

</details>

<details>
<summary><code>WindowsWpfBootstrap</code> and <code>MacWpfBootstrap</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `WindowsWpfBootstrap.Initialize` | method | `() → void` | Installs the Windows services. `Initialize` throws `InvalidOperationException` when the system text scale cannot be read or is not a positive number. |
| `MacWpfBootstrap.Initialize` | method | `() → void` | Installs the macOS services. `Initialize` throws `InvalidOperationException` when the system text scale cannot be read or is not a positive number. |

</details>

`WindowsWpfBootstrap` is in `RPF.Platform.Windows`. `MacWpfBootstrap` is in `RPF.Platform.MacOS`.

> [!IMPORTANT]
> **Limit: Linux is a separate package.** `PlatformBootstrap.TryInitialize` returns `false` on Linux. Linux uses `LinuxWpfBootstrap` from [RPF.Platform.Linux](other-packages.md#linux).

> [!WARNING]
> **Watch out: macOS target framework.** On macOS, `TryInitialize` throws `PlatformNotSupportedException` if the app was not built for `net10.0-macos` or `net11.0-macos`. The SDK does that when a Mac builds the app.

## 3D rendering (`RPF.Viewport`)

A **viewport** is the area where a 3D scene is drawn, such as a `Viewport3D` control. This package draws it for the `Portable` backend. The SDK adds it by default. See [3D graphics](../graphics/3d.md) and [Viewport3D](../controls/viewport-3d.md).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `SoftwareViewportProvider` | class | Draws 3D frames on a background thread. | `AcquireFrame`, `Statistics`, `ActiveNativeClientThreads`, `Dispose`, `DisposeAsync` |
| `SoftwareViewportStatistics` | record | Counters for diagnosis, such as frames drawn and bytes held. | `RenderedFrames`, `SubmittedFrames`, `ResidentBytes`, `MeshUploadBytes`, `DeviceKind`, `Backend`, `DeviceGeneration` (`ulong`, an id of the current device, `0` before start and after shutdown) |
| `ViewportStatusException` | class | An error used inside the renderer. It is not thrown to your code. It is in `RPF.Viewport.Software`. | |

<details>
<summary><code>SoftwareViewportProvider</code> members that throw</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `AcquireFrame` | method | `(ViewportSceneSource source, double dpiScaleX, double dpiScaleY)` → `IViewportFrameLease?` | Gets a drawn frame of the scene. Throws `ObjectDisposedException` after `Dispose`. |

</details>

## See also

- [Other packages](other-packages.md)
- [Platform](../platform/README.md)
- [Architecture](../platform/architecture.md)
