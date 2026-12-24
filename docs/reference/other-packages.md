# Other packages

[Docs](../README.md) > [API reference](README.md) > Other packages

These are the smaller assemblies that the main reference pages do not cover. Most of them work behind the scenes, so most apps never name their types. Read this page when you meet a type name and want to know what it is. For members that follow a naming pattern, see [member conventions](member-conventions.md).

A **namespace** is a named group of types. Each section names the namespace to write in your `using` line.

## Browser engine

`WebBrowser` shows web pages. In a portable app it needs the Servo engine, which you supply yourself. [Web browser engine](../platform/web-browser-engine.md) explains the setup. The namespace is `RPF.Browser.Servo`.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `ServoBrowserBackendFactory` | class | Creates browser views that use a Servo engine file. | `CreateBackend` |
| `ServoBrowserBackend` | class | Connects one Servo view to `WebBrowser`. | `Navigate`, `GoBack`, `InvokeScript`, `LoadCompleted`, `Navigating` |
| `ServoBrowserSession` | class | One browsing session that you drive yourself. It is experimental. | `Load`, `Pump`, `EvaluateJavaScriptAsync`, `Frames`, `Resize` |
| `ServoFrame` | class | One picture of the page, as pixels. | `Width`, `Height`, `CopyPixels` |
| `ServoFramePresenter` | class | An element that draws a `ServoFrame`. | `Frame` |
| `ServoScriptValue` | struct | A simple value that a script returned. | `Kind`, `Boolean`, `Number`, `Text` |
| `ServoScriptValueKind` | enum | The type of that value. | Values: `Undefined`, `Null`, `Boolean`, `Number`, `Text` |
| `ServoKeyModifiers` | enum | Helper keys held during input. You can combine values. | Values: `None`, `Shift`, `Control`, `Alt`, `Meta` |
| `ServoCompositionState` | enum | The step of an input method, used to type characters such as Japanese. | Values: `Start`, `Update`, `End`, `Dismiss` |
| `ServoWheelDeltaMode` | enum | The unit of a scroll wheel movement. | Values: `Pixel`, `Line`, `Page` |

<details>
<summary><code>ServoBrowserBackendFactory</code> and <code>ServoScriptValue</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `ServoBrowserBackendFactory` | constructor | `ServoBrowserBackendFactory(string engineLibraryPath)` | `ServoBrowserBackendFactory` throws `ArgumentException` for an empty path or one that is not absolute. |
| `CreateBackend` | method | `IBrowserBackend CreateBackend()` | `CreateBackend` throws `InvalidOperationException` when the engine file is missing or its path is invalid. |
| `Boolean` | property | `bool` (get only) | The `true` or `false` result. `Boolean` throws `InvalidOperationException` for another kind of value. |
| `Number` | property | `double` (get only) | The number result. `Number` throws `InvalidOperationException` for another kind of value. |
| `Text` | property | `string` (get only) | The text result. `Text` throws `InvalidOperationException` for another kind of value. |
| `ServoFramePresenter.Frame` | property | `ServoFrame?` | The picture to draw. The default for `Frame` is `null`. |

</details>

<details>
<summary><code>ServoBrowserBackend</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `AllowNewWindows` | property | `bool` | Lets the page open new windows. The default is `false`. Another thread throws `InvalidOperationException`. `AllowNewWindows` throws `ObjectDisposedException` after `Dispose`. |
| `CanGoBack` | property | `bool (get only)` | `true` when there is a page to go back to. Throws `ObjectDisposedException` after `Dispose`. Another thread throws `InvalidOperationException`. |
| `CanGoForward` | property | `bool (get only)` | `true` when there is a page to go forward to. Throws `ObjectDisposedException` after `Dispose`. Another thread throws `InvalidOperationException`. |
| `ClosedStates` | property | `IObservable<bool> (get only)` | Sends `IsClosed`, then each change. Another thread throws `InvalidOperationException`. `ClosedStates` throws `ObjectDisposedException` after `Dispose`. |
| `DialogHandler` | property | `Func<BrowserDialogRequest, BrowserDialogResponse>?` | Your function that answers page dialogs such as `alert`. The default is `null`. `DialogHandler` throws `InvalidOperationException` off the view's thread and `ObjectDisposedException` after `Dispose`. |
| `Document` | property | `object? (get only)` | Limit: always throws `NotSupportedException`. Use `InvokeScript` to read the page. |
| `Frame` | property | `ImageSource? (get only)` | The latest picture of the page, or `null` before the first frame. Another thread throws `InvalidOperationException`. After `Dispose` it throws `ObjectDisposedException`. |
| `IsClosed` | property | `bool (get only)` | `true` after the page asked to close its window. Another thread throws `InvalidOperationException`. `IsClosed` throws `ObjectDisposedException` after `Dispose`. |
| `ObjectForScripting` | property | `object?` | Limit: setting an object throws `NotSupportedException`. Scripts cannot call .NET objects. Another thread throws `InvalidOperationException`. After `Dispose` it throws `ObjectDisposedException`. |
| `RuntimeLifetime` | property | `IBrowserRuntimeLifetime (get only)` | The object that controls when the Servo runtime of this thread shuts down. |
| `Source` | property | `Uri? (get only)` | The address of the current page, or `null` before the first load. Another thread throws `InvalidOperationException`. After `Dispose` it throws `ObjectDisposedException`. |
| `FrameChanged` | event | `EventHandler?` | Raised when a new picture is ready. |
| `LoadCompleted` | event | `EventHandler<BrowserNavigationEventArgs>?` | Raised when a page finishes loading. |
| `Navigated` | event | `EventHandler<BrowserNavigationEventArgs>?` | Raised when the browser has moved to a new page. |
| `Navigating` | event | `EventHandler<BrowserNavigatingEventArgs>?` | Raised before a page change, so you can cancel it. |
| `Dispose` | method | `() → void` | Closes the view. Throws `InvalidOperationException` off the view's thread. |
| `GoBack` | method | `() → void` | Goes to the previous page. Throws `ObjectDisposedException` after `Dispose`. Another thread throws `InvalidOperationException`. |
| `GoForward` | method | `() → void` | Goes to the next page. Throws `ObjectDisposedException` after `Dispose`. Another thread throws `InvalidOperationException`. |
| `InvokeScript` | method | `(string scriptName, object[] arguments) → object?` | Calls a JavaScript function on the page. Arguments may be `null`, text, `bool` or numbers. Other argument types throw `NotSupportedException`. A blank name throws `ArgumentException`. Another thread throws `InvalidOperationException`. After `Dispose` it throws `ObjectDisposedException`. |
| `Navigate` | method | `(BrowserNavigationRequest request) → void` | Loads the requested address. Throws `ArgumentNullException` for `null`. It throws `InvalidOperationException` when too many navigations are waiting. After `Dispose` it throws `ObjectDisposedException`. |
| `NavigateToStream` | method | `(Stream stream) → void` | Shows HTML read from a stream. Throws `ArgumentNullException` for `null`. Another thread throws `InvalidOperationException`. After `Dispose` it throws `ObjectDisposedException`. |
| `NavigateToString` | method | `(string text) → void` | Shows HTML from a string. Throws `ArgumentNullException` for `null`. `NavigateToString` throws `InvalidOperationException` off the view's thread or with too many navigations waiting, and `ObjectDisposedException` after `Dispose`. |
| `Pump` | method | `() → void` | Runs the engine's waiting work and raises events. Call it from the view's thread. A crashed page throws `InvalidOperationException`. After `Dispose` it throws `ObjectDisposedException`. |
| `Refresh` | method | `(bool noCache) → void` | Loads the current page again. Pass `true` to skip the cache. Another thread throws `InvalidOperationException`. After `Dispose` it throws `ObjectDisposedException`. |
| `Resize` | method | `(Size size, double scale) → void` | Sets the view size and screen scale. Throws `ArgumentOutOfRangeException` for a negative, infinite or too large size, or a scale of `0` or less. Another thread throws `InvalidOperationException`. After `Dispose` it throws `ObjectDisposedException`. |
| `SendKey` | method | `(BrowserKeyEvent input) → bool` | Sends a key press or release to the page. Returns `true` when the event is accepted. Another thread throws `InvalidOperationException`. `SendKey` throws `ObjectDisposedException` after `Dispose`. |
| `SendPointer` | method | `(BrowserPointerEvent input) → void` | Sends a mouse or pointer action to the page. Throws `ArgumentOutOfRangeException` for an unknown action. Another thread throws `InvalidOperationException`. `SendPointer` throws `ObjectDisposedException` after `Dispose`. |
| `SendText` | method | `(string text) → bool` | Types text into the page. Throws `ArgumentNullException` for `null`. Another thread throws `InvalidOperationException`. `SendText` throws `ObjectDisposedException` after `Dispose`. |
| `SendWheel` | method | `(BrowserWheelEvent input) → bool` | Sends a scroll wheel movement to the page. Another thread throws `InvalidOperationException`. `SendWheel` throws `ObjectDisposedException` after `Dispose`. |
| `SetFocus` | method | `(bool focused) → void` | Gives or removes keyboard focus. Another thread throws `InvalidOperationException`. `SetFocus` throws `ObjectDisposedException` after `Dispose`. |
| `TryTakePopup` | method | `(int width, int height, out IBrowserBackend? child) → bool` | Returns the next window that the page opened, or `false`. Throws `AggregateException` when both setup and cleanup of the new view fail. Another thread throws `InvalidOperationException`. `TryTakePopup` throws `ObjectDisposedException` after `Dispose`. |

</details>

<details>
<summary><code>ServoBrowserSession</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `AllowNewWindows` | property | `bool` | Accepts up to sixteen new child windows that you have not yet taken. The default is `false`. `AllowNewWindows` throws `ObjectDisposedException` after `Dispose`. |
| `ServoBrowserSession` | constructor | `ServoBrowserSession(string engineLibraryPath, int width, int height)` | `ServoBrowserSession` throws `ArgumentException` for a path that is not absolute, `ArgumentOutOfRangeException` for a size outside 1 to 4096, and `NotSupportedException` for a wrong engine version. |
| `CanGoBack` | property | `bool (get only)` | `true` when the history has a previous page. Throws `InvalidDataException` when the engine answers with unknown data. A native failure, or a call from inside `Pump`, throws `InvalidOperationException`. |
| `CanGoForward` | property | `bool (get only)` | `true` when the history has a next page. Throws `InvalidDataException` when the engine answers with unknown data. A native failure, or a call from inside `Pump`, throws `InvalidOperationException`. |
| `ClosedStates` | property | `IObservable<bool> (get only)` | Sends `IsClosed`, then each change. |
| `CurrentUri` | property | `Uri? (get only)` | The address the engine reports now, or `null`. Throws `InvalidDataException` for an address it cannot read. `CurrentUri` throws `ObjectDisposedException` after `Dispose`, and `InvalidOperationException` from inside `Pump`. |
| `DialogHandler` | property | `Func<BrowserDialogRequest, BrowserDialogResponse>?` | Your function that answers page dialogs. The default is `null`. `DialogHandler` throws `ObjectDisposedException` after `Dispose`, and `InvalidOperationException` from inside `Pump`. |
| `DialogHandlingEnabled` | property | `bool (get only)` | `true` while a dialog handler is set. The default is `false`. |
| `DialogHandlingStates` | property | `IObservable<bool> (get only)` | Sends `DialogHandlingEnabled`, then each change. |
| `Frames` | property | `IObservable<ServoFrame?> (get only)` | Sends the current picture, then each new one. |
| `IsClosed` | property | `bool (get only)` | `true` after `Pump` saw a close request. The default is `false`. |
| `LastFrame` | property | `ServoFrame? (get only)` | The latest picture as RGBA pixels, or `null`. The default is `null`. |
| `NativeLoadStatus` | property | `int (get only)` | The engine's raw load status number. It is `-1` before the first load event. The default is `-1`. |
| `NativeLoadStatuses` | property | `IObservable<int> (get only)` | Sends `NativeLoadStatus`, then each change. |
| `NewWindowPolicies` | property | `IObservable<bool> (get only)` | Sends `AllowNewWindows`, then each change. |
| `RequestedUri` | property | `Uri? (get only)` | The address you asked for last. A redirect does not change it. The default is `null`. |
| `RequestedUris` | property | `IObservable<Uri?> (get only)` | Sends `RequestedUri`, then each change. |
| `ClearTextInput` | method | `() → void` | Drops pending links between key events and typed text. `ClearTextInput` throws `ObjectDisposedException` after `Dispose`, and `InvalidOperationException` from inside `Pump`. |
| `CommitText` | method | `(string text) → void`<br>`(string text, ulong stroke) → void` | Types text into the page without a key event. The second form ties it to a key stroke number. Throws `ArgumentNullException` for `null`, and `ArgumentException` for text over 65536 UTF-8 bytes. `CommitText` throws `ObjectDisposedException` after `Dispose`, and `InvalidOperationException` from inside `Pump`. |
| `Composition` | method | `(ServoCompositionState state, string text) → void` | Sends one step of an input method. Throws `ArgumentNullException` for `null` text, and `ArgumentException` when `Dismiss` has text. A bad state throws `ArgumentOutOfRangeException`. `Composition` throws `ObjectDisposedException` after `Dispose`, and `InvalidOperationException` from inside `Pump`. |
| `Dispose` | method | `() → void` | Closes the session. Call it on the thread that created it, or it throws `InvalidOperationException`. A second call does nothing. |
| `EvaluateJavaScript` | method | `(string script, TimeSpan timeout) → ServoScriptValue` | Runs a script and waits for a simple value. The timeout must be over zero and at most one minute. Throws `TimeoutException` when it runs out. A script error throws `InvalidOperationException`, and an unsupported result throws `NotSupportedException`. After `Dispose` it throws `ObjectDisposedException`. Bad arguments throw `ArgumentNullException`, `ArgumentException` or `ArgumentOutOfRangeException`. Bad native data throws `InvalidDataException`, and failed cleanup throws `AggregateException`. |
| `EvaluateJavaScriptAsync` | method | `(string script) → Task<ServoScriptValue>`<br>`(string script, CancellationToken cancellationToken) → Task<ServoScriptValue>` | Runs a script and returns a simple value. You must keep calling `Pump`. Throws `ArgumentException` for a script over 1 MiB, and `InvalidOperationException` with 64 requests already waiting. A `null` script throws `ArgumentNullException`. An unsupported result throws `NotSupportedException`, and bad native data throws `InvalidDataException`. `EvaluateJavaScriptAsync` throws `ObjectDisposedException` after `Dispose`. |
| `GoBack` | method | `() → void` | Goes to the previous page. A native failure, or a call from inside `Pump`, throws `InvalidOperationException`. |
| `GoForward` | method | `() → void` | Goes to the next page. A native failure, or a call from inside `Pump`, throws `InvalidOperationException`. |
| `Keyboard` | method | `(bool down, string key, string code, ServoKeyModifiers modifiers, int location, bool repeat, bool composing) → void` | Sends a browser key event. Throws `ArgumentNullException` for a `null` key or code, and `ArgumentOutOfRangeException` for a bad modifier or location. `Keyboard` throws `ArgumentException` for text over 65536 UTF-8 bytes, `ObjectDisposedException` after `Dispose`, and `InvalidOperationException` from inside `Pump`. |
| `KeyboardForText` | method | `(bool down, string key, string code, ServoKeyModifiers modifiers, int location, bool repeat, ulong stroke) → void` | Like `Keyboard`, but `CommitText` inserts the characters. The stroke number must not be `0`, or it throws `ArgumentOutOfRangeException`. A `null` key or code throws `ArgumentNullException`. `KeyboardForText` throws `ArgumentException` for text over 65536 UTF-8 bytes, `ObjectDisposedException` after `Dispose`, and `InvalidOperationException` from inside `Pump`. |
| `Load` | method | `(Uri uri) → void`<br>`(Uri uri, string headers) → void`<br>`(Uri uri, ReadOnlyMemory<byte> postData, string? headers) → void` | Loads an absolute address, with optional headers and request body. Throws `ArgumentNullException` or `ArgumentException` for a bad address. `Load` throws `ObjectDisposedException` after `Dispose`, and `InvalidOperationException` from inside `Pump`. |
| `PointerCancel` | method | `() → void`<br>`(ServoKeyModifiers modifiers) → void` | Cancels a held mouse press without a click. `PointerCancel` throws `ArgumentOutOfRangeException` for a bad modifier, `ObjectDisposedException` after `Dispose`, and `InvalidOperationException` from inside `Pump`. |
| `PointerLeave` | method | `() → void`<br>`(ServoKeyModifiers modifiers) → void` | Says the pointer left the page area. A bad value throws `ArgumentOutOfRangeException`. `PointerLeave` throws `ObjectDisposedException` after `Dispose`, and `InvalidOperationException` from inside `Pump`. |
| `PointerMove` | method | `(double x, double y) → void`<br>`(double x, double y, ServoKeyModifiers modifiers) → void` | Moves the pointer. Positions must be finite, or it throws `ArgumentOutOfRangeException`. `PointerMove` throws `ObjectDisposedException` after `Dispose`, and `InvalidOperationException` from inside `Pump`. |
| `PointerPress` | method | `(double x, double y) → void`<br>`(double x, double y, int button) → void`<br>`(double x, double y, int button, ServoKeyModifiers modifiers) → void` | Presses a mouse button, the main one by default. A bad button number throws `ArgumentOutOfRangeException`. `PointerPress` throws `ObjectDisposedException` after `Dispose`, and `InvalidOperationException` from inside `Pump`. |
| `PointerRelease` | method | `(double x, double y) → void`<br>`(double x, double y, int button) → void`<br>`(double x, double y, int button, ServoKeyModifiers modifiers) → void` | Releases a mouse button, the main one by default. A bad button number throws `ArgumentOutOfRangeException`. `PointerRelease` throws `ObjectDisposedException` after `Dispose`, and `InvalidOperationException` from inside `Pump`. |
| `Pump` | method | `() → void` | Raises waiting events and runs the engine. Call it often on the session's thread. Calling it from inside one of its own events throws `InvalidOperationException`. After `Dispose` it throws `ObjectDisposedException`. Bad native data throws `InvalidDataException`. `Pump` throws `AggregateException` when a page dialog and its cleanup both fail. |
| `Reload` | method | `() → void`<br>`(bool noCache) → void` | Loads the current page again. Pass `true` to skip the cache. A native failure, or a call from inside `Pump`, throws `InvalidOperationException`. `Reload` throws `ObjectDisposedException` after `Dispose`. |
| `Resize` | method | `(int width, int height) → void`<br>`(int width, int height, double deviceScale) → void` | Sets the view size in pixels and the screen scale, `1` by default. A scale of `0` or less throws `ArgumentOutOfRangeException`. A native failure, or a call from inside `Pump`, throws `InvalidOperationException`. |
| `SetFocused` | method | `(bool focused) → void` | Gives or removes browser focus. `SetFocused` throws `ObjectDisposedException` after `Dispose`, and `InvalidOperationException` from inside `Pump`. |
| `TryTakePopup` | method | `(int width, int height, out ServoBrowserSession? child) → bool` | Returns the next accepted child window, or `false`. Throws `InvalidDataException` when the engine sends bad data. `TryTakePopup` throws `ArgumentOutOfRangeException` for a width or height outside 1 to 4096, and `ObjectDisposedException` after `Dispose`. |
| `Wheel` | method | `(double x, double y, double deltaX, double deltaY, ServoWheelDeltaMode mode) → void`<br>`(double x, double y, double deltaX, double deltaY, ServoWheelDeltaMode mode, ServoKeyModifiers modifiers) → void` | Sends a scroll movement in pixels, lines or pages. A bad mode or number throws `ArgumentOutOfRangeException`. `Wheel` throws `ObjectDisposedException` after `Dispose`, and `InvalidOperationException` from inside `Pump`. |
| `ShutdownCurrentThreadRuntime` | static method | `() → void` | Releases every Servo runtime this thread owns. Close all views first, or it throws `InvalidOperationException`. |

</details>

<details>
<summary><code>ServoFrame</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `ByteLength` | property | `int (get only)` | The number of bytes of pixel data. |
| `Height` | property | `int (get only)` | The height in pixels. |
| `Sequence` | property | `uint (get only)` | A counter the engine gives each picture. |
| `Width` | property | `int (get only)` | The width in pixels. |
| `CopyPixels` | method | `(Span<byte> destination) → void` | Copies the pixels into your buffer. |

</details>

> [!IMPORTANT]
> **Limit: no engine included.** The package does not contain Servo, and a standard Servo release does not work. You supply a build with the functions RPF calls.

If you create a `ServoBrowserSession`, dispose it on the thread that made it. Then call `ServoBrowserSession.ShutdownCurrentThreadRuntime()` on that thread before it ends. You cannot start the engine again after that. The `WebBrowser` control does this for you.

## Media playback

`RPF.Media` plays audio and video for `MediaElement` in portable apps. See [media playback](../graphics/media-playback.md). The namespace is `RPF.Media`.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `FFmpegMediaProvider` | class | Opens media files and network streams with FFmpeg. | `OpenAsync`, `DisposeAsync`, `ActiveNativeClientThreads` (`int`, the running FFmpeg worker threads, `0` until media is opened) |
| `IFFmpegMediaDiagnostics` | interface | Reports how playback is going. | `Statistics`, `GetSnapshotAsync` |
| `FFmpegMediaStatistics` | record | Counters such as dropped frames and missing audio. | `DroppedFrames`, `AudioUnderruns`, `AudioDeviceOpened` |

<details>
<summary><code>FFmpegMediaProvider</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `OpenAsync` | method | `ValueTask<IMediaSession> OpenAsync(MediaOpenRequest request, CancellationToken cancellationToken)` | Opens media. `OpenAsync` throws `ArgumentException` for bad settings or a bad file path, `NotSupportedException` for an unsupported address, and `ObjectDisposedException` after disposal. |

</details>

<details>
<summary><code>FFmpegMediaStatistics</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `DroppedFrames` | property | `ulong` | Video frames dropped to keep up. |
| `AudioUnderruns` | property | `ulong` | Times the audio device ran out of data. |
| `RetainedVideoBytes` | property | `ulong` | Memory held by converted video frames, including frames still in use. |
| `QueuedAudioFrames` | property | `ulong` | Audio frames waiting to play. |
| `PendingCommands` | property | `uint` | Commands waiting for the playback thread. |
| `AudioDeviceOpened` | property | `bool` | `true` when a real audio device opened. |
| `AudioClockEstimated` | property | `bool` | `true` when audio timing includes an estimate of device delay. |
| `LatePreviewFramesAcquired` | property | `ulong` | Late preview frames that were used. The default is `0`. |

</details>

> [!IMPORTANT]
> **Limit: FFmpeg is not included.** Playback needs the FFmpeg 6.1 to 9 shared libraries on the computer.

## Loading compiled windows and WPF apps

| Type | Namespace | Kind | What it is for | Main members |
| --- | --- | --- | --- | --- |
| `BamlComponentLoader` | `RPF.Baml` | class | Loads BAML, the compiled form of XAML. See [precompiled WPF assemblies](../platform/precompiled-wpf-assemblies.md). | `LoadComponent`, `Load`, `LoadRoot` |
| `WpfCompatibilityHost` | `RPF.Wpf.Compatibility` | class | Runs an app compiled against Microsoft's WPF on RPF. | `Run`, `RunAsync`, `Launch`, `LaunchAsync` |

<details>
<summary><code>BamlComponentLoader</code> and <code>WpfCompatibilityHost</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `LoadComponent` | method | `void LoadComponent(object component, Uri resourceLocator)` | Fills an object from BAML. `LoadComponent` throws `FileNotFoundException` when the compiled component is missing. |
| `LoadRoot` | method | `object LoadRoot(Stream stream, Uri baseUri, Assembly? resourceAssembly)` | Builds the root object. `LoadRoot` throws `InvalidDataException` when it cannot create that type. |
| `Run` | static method | `int Run(string applicationPath, string entryType, string method)` | Runs an app file. `Run` throws `ArgumentException` for an empty argument and `InvalidOperationException` when the method returns the wrong type. `Run` throws `TypeLoadException` or `MissingMethodException` when the type or method is missing. |
| `RunAsync` | static method | `Task<int> RunAsync(string applicationPath, string entryType, string method)` | The same for a task method. `RunAsync` throws `ArgumentException` for an empty argument and `InvalidOperationException` for a wrong return type or result. `RunAsync` throws `TypeLoadException` or `MissingMethodException` when the type or method is missing. |
| `Launch` | static method | `int Launch(Assembly application, string entryType, string method)` | Like `Run`, for a loaded assembly. `Launch` throws `ArgumentException` for an empty name and `InvalidOperationException` for a wrong return type. `Launch` throws `TypeLoadException` or `MissingMethodException` when the type or method is missing. |
| `LaunchAsync` | static method | `Task<int> LaunchAsync(Assembly application, string entryType, string method)` | Like `RunAsync`, for a loaded assembly. `LaunchAsync` throws `ArgumentException` for an empty name and `InvalidOperationException` for a wrong return type or result. `LaunchAsync` throws `TypeLoadException` or `MissingMethodException` when the type or method is missing. |

</details>

> [!IMPORTANT]
> **Limit: compatibility host.** It covers only the APIs and compiled markup that RPF supports. It cannot run single-file or Native AOT apps.

## Linux

These types are for Linux only. They use [Wayland and D-Bus](../platform/linux.md). See also [accessibility](../platform/accessibility.md).

| Type | Namespace | Kind | What it is for | Main members |
| --- | --- | --- | --- | --- |
| `LinuxWpfBootstrap` | `RPF.Platform.Linux` | class | Installs the Linux windows, input and clipboard services. The SDK calls it. | `Initialize` |
| `WaylandChildSurfaces` | `RPF.Platform.Linux` | class | Makes a drawing surface that an `HwndHost` shows over a window. | `IsAvailable`, `CreateSurface`, `SetContent`, `DestroySurface` |
| `WaylandProtocolException` | `RPF.Wayland` | class | A fatal error in the talk with the display server. | |
| `DBusConnection` | `RPF.Linux.DBus` | class | One connection to D-Bus that you own and dispose. | `ConnectSessionAsync`, `ConnectSystemAsync`, `ListNamesAsync`, `GetNameOwnerAsync`, `WatchNameOwnerChangedAsync` |
| `DBusNameOwnerChange` | `RPF.Linux.DBus` | struct | A D-Bus name moved from one owner to another. | `Name`, `PreviousOwner`, `NewOwner` |
| `AtSpiBridge` | `RPF.Linux.AtSpi` | class | Lets Linux screen readers read your app. | `StartAsync`, `IsAssistiveTechnologyEnabledAsync`, `Dispose` |
| `AtSpiBridgeWatcher` | `RPF.Linux.AtSpi` | class | Runs the bridge only while a screen reader is on. | `WatchAsync`, `IsServing`, `DisposeAsync` |
| `AtSpiBridgeOptions` | `RPF.Linux.AtSpi` | class | Settings for the bridge. | `BusAddress`, `ApplicationName` |
| `AccessibilityOptions` | `RPF.Accessibility` | class | Settings shared by the accessibility backends. | `ApplicationName`, `OriginX`, `OriginY` |

<details>
<summary><code>LinuxWpfBootstrap</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Initialize` | static method | `() → void` | Installs the window and input services for this system. `Initialize` throws `PlatformNotSupportedException` when no window backend exists for it. |

</details>

<details>
<summary><code>DBusConnection</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Address` | property | `string (get only)` | The bus address this connection uses. |
| `ProtocolConnection` | property | `DBusConnection (get only)` | The underlying `Tmds.DBus.Protocol` connection, for other methods and signals. Throws `ObjectDisposedException` after `Dispose`. |
| `UniqueName` | property | `string? (get only)` | The name the bus gave this connection. It is `null` for a direct peer connection. |
| `Dispose` | method | `() → void` | Closes the connection and its subscriptions. A second call does nothing. |
| `GetIdAsync` | method | `(CancellationToken cancellationToken = default) → Task<string>` | Returns the id of the bus daemon. Throws `ObjectDisposedException` after `Dispose`. |
| `GetNameOwnerAsync` | method | `(string name, CancellationToken cancellationToken = default) → Task<string?>` | Returns the connection that owns a name, or `null`. A blank name throws `ArgumentException`. `GetNameOwnerAsync` throws `ObjectDisposedException` after `Dispose`. |
| `ListNamesAsync` | method | `(CancellationToken cancellationToken = default) → Task<string[]>` | Returns all names on the bus. `ListNamesAsync` throws `ObjectDisposedException` after `Dispose`. |
| `NameHasOwnerAsync` | method | `(string name, CancellationToken cancellationToken = default) → Task<bool>` | Returns `true` when a name has an owner. A blank name throws `ArgumentException`. `NameHasOwnerAsync` throws `ObjectDisposedException` after `Dispose`. |
| `WaitForDisconnectAsync` | method | `(CancellationToken cancellationToken = default) → Task<Exception?>` | Completes when the connection closes. The result is the error that closed it, or `null`. `WaitForDisconnectAsync` throws `ObjectDisposedException` after `Dispose`. |
| `WatchNameOwnerChangedAsync` | method | `(Action<Notification<DBusNameOwnerChange>> handler, SynchronizationContext? synchronizationContext = null, CancellationToken cancellationToken = default) → Task<IDisposable>` | Calls your handler when a name changes owner, until you dispose the result. A `null` handler throws `ArgumentNullException`. `WatchNameOwnerChangedAsync` throws `ObjectDisposedException` after `Dispose`. |
| `ConnectAsync` | static method | `(string address, CancellationToken cancellationToken = default) → Task<DBusConnection>` | Connects to an address you give. A blank address throws `ArgumentException`. On a system other than Linux it throws `PlatformNotSupportedException`. |
| `ConnectSessionAsync` | static method | `(CancellationToken cancellationToken = default) → Task<DBusConnection>` | Connects to the session bus in `DBUS_SESSION_BUS_ADDRESS`. Throws `InvalidOperationException` when that variable is not set. Off Linux it throws `PlatformNotSupportedException`. |
| `ConnectSystemAsync` | static method | `(CancellationToken cancellationToken = default) → Task<DBusConnection>` | Connects to the system bus. Off Linux it throws `PlatformNotSupportedException`. |

</details>

**Accessibility** means letting people use your app with tools such as screen readers.

## Touch manipulations

These types do the math for [manipulations and inertia](../platform/touch-stylus-and-manipulation.md). Most apps use the events on elements instead. See [touch, stylus and manipulation](../platform/touch-stylus-and-manipulation.md). The namespace is `System.Windows.Input.Manipulations`.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `ManipulationProcessor2D` | class | Turns finger positions into movement, scaling and rotation. | `ProcessManipulators`, `CompleteManipulation`, `Started`, `Delta`, `Completed` |
| `InertiaProcessor2D` | class | Continues the movement and slows it down. | `Process`, `Complete`, `IsRunning`, `Delta` |
| `Manipulator2D` | struct | One finger or pen, with an id and a position. | `Id`, `X`, `Y` |
| `Manipulations2D` | enum | Which movements to report. You can combine values. | Values: `None`, `TranslateX`, `TranslateY`, `Translate`, `Scale`, `Rotate`, `All` |
| `ManipulationDelta2D` | class | How much something moved, grew or turned. | `TranslationX`, `ScaleX`, `Rotation`, `ExpansionX` |
| `ManipulationVelocities2D` | class | How fast it moves. | `LinearVelocityX`, `AngularVelocity`, `Zero` |
| `Manipulation2DStartedEventArgs` | class | Data when a manipulation starts. | `OriginX`, `OriginY` |
| `Manipulation2DDeltaEventArgs` | class | Data for each change. | `Delta`, `Cumulative`, `Velocities` |
| `Manipulation2DCompletedEventArgs` | class | Data when it ends. | `Total`, `Velocities` |
| `ManipulationParameters2D` | class | Base class for processor settings. | |
| `ManipulationPivot2D` | class | The point that a one-finger turn goes around. | `X`, `Y`, `Radius` |
| `InertiaParameters2D` | class | Base class for inertia settings. | |
| `InertiaTranslationBehavior2D` | class | How a slide slows. | `InitialVelocityX`, `DesiredDeceleration`, `DesiredDisplacement` |
| `InertiaRotationBehavior2D` | class | How a turn slows. | `InitialVelocity`, `DesiredRotation` |
| `InertiaExpansionBehavior2D` | class | How growth slows. | `InitialVelocityX`, `InitialRadius`, `DesiredExpansionX` |

<details>
<summary><code>Manipulator2D</code> and <code>ManipulationPivot2D</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Manipulator2D.X` | property | `float` | The position across. `X` throws `ArgumentOutOfRangeException` for `NaN` or an infinite value. |
| `Manipulator2D.Y` | property | `float` | The position down. `Y` throws `ArgumentOutOfRangeException` for `NaN` or an infinite value. |
| `ManipulationPivot2D.X` | property | `float` | The pivot position across. `X` throws `ArgumentOutOfRangeException` for an infinite value. |
| `ManipulationPivot2D.Y` | property | `float` | The pivot position down. `Y` throws `ArgumentOutOfRangeException` for an infinite value. |
| `ManipulationPivot2D.Radius` | property | `float` | The size of the pivot area. `Radius` throws `ArgumentOutOfRangeException` for a value below `1`. `NaN` is allowed. |

</details>

<details>
<summary><code>InertiaExpansionBehavior2D</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `DesiredDeceleration` | property | `float` | How fast growth slows. The default is `NaN`, which means not set. Setting it clears the targets. Bad values throw `ArgumentOutOfRangeException`. |
| `DesiredExpansionX` | property | `float` | How far to grow sideways. The default is `NaN`. Setting it clears `DesiredDeceleration`. It must be finite and not negative. A bad value throws `ArgumentOutOfRangeException`. |
| `DesiredExpansionY` | property | `float` | How far to grow up and down. The default is `NaN`. Setting it clears `DesiredDeceleration`. It must be finite and not negative. A bad value throws `ArgumentOutOfRangeException`. |
| `InitialRadius` | property | `float` | The average distance of the fingers at the start. The default is `1`. Values below `1` throw `ArgumentOutOfRangeException`. |
| `InitialVelocityX` | property | `float` | The sideways growth speed at the start. The default is `NaN`. Infinity throws `ArgumentOutOfRangeException`. |
| `InitialVelocityY` | property | `float` | The vertical growth speed at the start. The default is `NaN`. Infinity throws `ArgumentOutOfRangeException`. |

</details>

<details>
<summary><code>InertiaTranslationBehavior2D</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `DesiredDeceleration` | property | `float` | How fast the slide slows. The default is `NaN`. Setting it clears `DesiredDisplacement`. It must be finite and not negative. A bad value throws `ArgumentOutOfRangeException`. |
| `DesiredDisplacement` | property | `float` | How far to slide. The default is `NaN`. Setting it clears `DesiredDeceleration`. It must be finite and not negative. A bad value throws `ArgumentOutOfRangeException`. |
| `InitialVelocityX` | property | `float` | The sideways speed at the start. The default is `NaN`. Infinity throws `ArgumentOutOfRangeException`. |
| `InitialVelocityY` | property | `float` | The vertical speed at the start. The default is `NaN`. Infinity throws `ArgumentOutOfRangeException`. |

</details>

<details>
<summary><code>InertiaRotationBehavior2D</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `DesiredRotation` | property | `float` | How far to turn, in radians. `DesiredRotation` throws `ArgumentOutOfRangeException` for a negative, `NaN` or infinite value. |
| `InitialVelocity` | property | `float` | The turning speed at the start. The default is `NaN`. `InitialVelocity` throws `ArgumentOutOfRangeException` for `NaN` or infinity. |

</details>

<details>
<summary><code>InertiaProcessor2D</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `ExpansionBehavior` | property | `InertiaExpansionBehavior2D` | Settings for growth. `null` means defaults. |
| `InitialOriginX` | property | `float` | The starting point across. `InitialOriginX` throws `ArgumentOutOfRangeException` for `NaN` or infinity, and `InvalidOperationException` while the motion runs. |
| `InitialOriginY` | property | `float` | The starting point down. `InitialOriginY` throws `ArgumentOutOfRangeException` for `NaN` or infinity, and `InvalidOperationException` while the motion runs. |
| `IsRunning` | property | `bool (get only)` | `true` while the motion continues. |
| `RotationBehavior` | property | `InertiaRotationBehavior2D` | Settings for turning. `null` means defaults. |
| `TranslationBehavior` | property | `InertiaTranslationBehavior2D` | Settings for sliding. `null` means defaults. |
| `Completed` | event | `EventHandler<Manipulation2DCompletedEventArgs>` | Raised when the motion ends. |
| `Delta` | event | `EventHandler<Manipulation2DDeltaEventArgs>` | Raised after each step while the motion continues. |
| `Complete` | method | `(long timestamp) → void` | Takes a last time stamp and ends the motion. A time stamp that goes backwards throws `ArgumentOutOfRangeException`. `Complete` throws `InvalidOperationException` when no starting speed was set. |
| `Process` | method | `(long timestamp) → bool` | Advances the motion to a time stamp in 100-nanosecond ticks. Returns `true` while it runs. Time stamps must not go backwards, or it throws `ArgumentOutOfRangeException`. Missing settings throw `InvalidOperationException`. |
| `SetParameters` | method | `(InertiaParameters2D parameters) → void` | Applies a translation, rotation or expansion behavior. `null` throws `ArgumentNullException`. |

</details>

<details>
<summary><code>ManipulationDelta2D</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `ExpansionX` | property | `float (get only)` | The change in sideways spread of the fingers, in units. |
| `ExpansionY` | property | `float (get only)` | The change in vertical spread of the fingers, in units. |
| `Rotation` | property | `float (get only)` | The turn, in radians. |
| `ScaleX` | property | `float (get only)` | The sideways size factor. `1` means no change. |
| `ScaleY` | property | `float (get only)` | The vertical size factor. `1` means no change. |
| `TranslationX` | property | `float (get only)` | The sideways movement, in units. |
| `TranslationY` | property | `float (get only)` | The vertical movement, in units. |

</details>

<details>
<summary><code>ManipulationProcessor2D</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `MinimumScaleRotateRadius` | property | `float` | The smallest distance from the center at which a finger can turn or scale. The default is `20` units. `MinimumScaleRotateRadius` throws `ArgumentOutOfRangeException` for a negative, `NaN` or infinite value. |
| `Pivot` | property | `ManipulationPivot2D` | The point a one-finger turn goes around. The default is `null`. |
| `SupportedManipulations` | property | `Manipulations2D` | The movements to report. Unknown values throw `ArgumentOutOfRangeException`. |
| `Completed` | event | `EventHandler<Manipulation2DCompletedEventArgs>` | Raised when a manipulation ends. |
| `Delta` | event | `EventHandler<Manipulation2DDeltaEventArgs>` | Raised for each change. |
| `Started` | event | `EventHandler<Manipulation2DStartedEventArgs>` | Raised when a manipulation starts. |
| `CompleteManipulation` | method | `(long timestamp) → void` | Ends the current manipulation now and raises `Completed`. A time stamp that goes backwards throws `ArgumentOutOfRangeException`. |
| `ProcessManipulators` | method | `(long timestamp, IEnumerable<Manipulator2D> manipulators) → void` | Takes all finger positions at one moment. Time stamps must not go backwards, or it throws `ArgumentOutOfRangeException`. |
| `SetParameters` | method | `(ManipulationParameters2D parameters) → void` | Applies new settings. `null` throws `ArgumentNullException`. |

</details>

<details>
<summary><code>ManipulationVelocities2D</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Zero` | static field | `ManipulationVelocities2D` | A value with every speed at zero. |
| `AngularVelocity` | property | `float (get only)` | The turning speed, in radians per millisecond. |
| `ExpansionVelocityX` | property | `float (get only)` | The sideways growth speed, in units per millisecond. |
| `ExpansionVelocityY` | property | `float (get only)` | The vertical growth speed, in units per millisecond. |
| `LinearVelocityX` | property | `float (get only)` | The sideways speed, in units per millisecond. |
| `LinearVelocityY` | property | `float (get only)` | The vertical speed, in units per millisecond. |

</details>

## Drawing and rendering

These types draw RPF visuals with SkiaSharp, a .NET library that draws 2D graphics. The SDK uses them for you. See [rendering](../graphics/rendering.md).

### Skia services (`RPF.Wpf.Skia`)

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `SkiaVisualRenderer` | class | Draws a visual and its children on a Skia canvas. | `Render`, `ViewportFrameProvider` |
| `SkiaVisualRasterizer` | class | Draws a visual into an array of pixels. | `Rasterize` |
| `SkiaVisualDocumentWriterFactory` | class | Creates writers that save visuals as PDF or XPS. | `CreatePdf`, `CreateXps` |
| `SkiaTextMeasurer` | class | Measures and shapes text. | `Measure`, `MeasureInk`, `Shape`, `ShapeGlyphs`, `BuildOutline` |
| `SkiaImageDecoder` | class | Reads PNG, JPEG, BMP, GIF, ICO and some TIFF pictures. | `Decode`, `DecodeFrames`, `EncodePng` |
| `VisualHitTester` | class | Finds the visual at a point. | `HitTest` |

<details>
<summary><code>SkiaVisualRenderer</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Render` | method | `void Render(Visual visual, SKCanvas canvas)` | Draws a visual. `Render` throws `NotSupportedException` for more than 128 nested visual brushes. |

</details>

<details>
<summary><code>SkiaImageDecoder</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Decode` | method | `(ReadOnlySpan<byte> encodedBytes) → BitmapSource`<br>`(ReadOnlySpan<byte> encodedBytes, BitmapCreateOptions options) → BitmapSource` | Turns picture bytes into a bitmap. Throws `FormatException` for data that cannot be read or is too large. `Decode` throws `NotSupportedException` for a format it does not read. |
| `DecodeBgra32` | method | `(ReadOnlySpan<byte> encodedBytes, out int width, out int height) → byte[]` | Returns raw pixels and the size. Throws `FormatException` for bad data and `NotSupportedException` for other formats than PNG, JPEG, BMP and GIF. |
| `DecodeFrameThumbnail` | method | `(ReadOnlySpan<byte> encodedBytes, int frameIndex, BitmapSource frame, BitmapCreateOptions options) → BitmapSource?` | Returns the small preview stored for one frame, or `null`. A `null` frame throws `ArgumentNullException`. Data that cannot be read throws `FormatException`. For an icon, `DecodeFrameThumbnail` throws `ArgumentOutOfRangeException` for a frame number that does not exist, and `NotSupportedException` for a frame order RPF cannot reproduce. |
| `DecodeFrames` | method | `(ReadOnlySpan<byte> encodedBytes, BitmapCreateOptions options) → IReadOnlyList<BitmapSource>` | Returns every frame. Limit: several frames work for GIF only. Other formats with several frames throw `NotSupportedException`. Data that cannot be read throws `FormatException`. |
| `EncodePng` | method | `(ReadOnlySpan<byte> encodedBytes) → byte[]` | Converts picture bytes to PNG. Throws `FormatException` for data that cannot be read or encoded. Other formats than PNG, JPEG, BMP and GIF throw `NotSupportedException`. |
| `TryReadFirstFrameSize` | method | `(ReadOnlySpan<byte> encodedBytes, out int pixelWidth, out int pixelHeight) → bool` | Reads the pixel size from the header without decoding. |
| `ValidateOnLoad` | method | `(ReadOnlySpan<byte> encodedBytes) → void` | Checks a JPEG picture for the errors that fail when it is loaded. For a damaged EXIF thumbnail directory, `ValidateOnLoad` throws `IOException` or `ArgumentException`. |

</details>

<details>
<summary><code>SkiaTextMeasurer</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `BuildOutline` | method | `(string text, double fontSize, Typeface? typeface, TextShapingOptions options) → Geometry?` | Returns the letter shapes as a geometry, or `null`. A `null` text throws `ArgumentNullException`, and a bad font size throws `ArgumentOutOfRangeException`. |
| `Measure` | method | `(string text, double fontSize) → Size`<br>`(string text, double fontSize, Typeface typeface) → Size`<br>`(string text, double fontSize, Typeface typeface, TextShapingOptions options) → Size` | Returns the size of the text. A `null` text throws `ArgumentNullException`, and a bad font size throws `ArgumentOutOfRangeException`. |
| `MeasureDecorationMetrics` | method | `(double fontSize, Typeface typeface) → TextDecorationMetrics` | Returns where underlines and strikethroughs go for a font. A `null` typeface throws `ArgumentNullException`, and a bad size throws `ArgumentOutOfRangeException`. `MeasureDecorationMetrics` throws `InvalidOperationException` when the font lacks a metric. |
| `MeasureInk` | method | `(string text, double fontSize) → Rect`<br>`(string text, double fontSize, Typeface typeface) → Rect` | Returns the box around the drawn pixels of the text. Throws the same exceptions as `Measure`. A `null` text throws `ArgumentNullException`, and a bad size throws `ArgumentOutOfRangeException`. |
| `Shape` | method | `(string text, double fontSize, Typeface typeface) → IReadOnlyList<TextCluster>`<br>`(string text, double fontSize, Typeface typeface, TextShapingOptions options) → IReadOnlyList<TextCluster>` | Splits text into clusters, which are the letters as drawn. Throws the same exceptions as `Measure`. A `null` text throws `ArgumentNullException`, and a bad size throws `ArgumentOutOfRangeException`. |
| `ShapeGlyphs` | method | `(string text, double fontSize, Typeface? typeface, TextShapingOptions options) → ShapedText?` | Returns the glyphs and their positions, or `null`. Throws the same exceptions as `Measure`. A `null` text throws `ArgumentNullException`, and a bad size throws `ArgumentOutOfRangeException`. |

</details>

> [!NOTE]
> **`CreateXps` can return `null`.** It does so when SkiaSharp cannot create XPS output. Check the result.

### GPU and frame rendering

These types draw with the [GPU](../graphics/rendering.md).

| Type | Namespace | Kind | What it is for | Main members |
| --- | --- | --- | --- | --- |
| `GpuContextFactory` | `RPF.Gpu` | class | Creates a GPU drawing context with Vulkan, Direct3D 12 or Metal. | `TryCreate`, `TryCreateVulkan`, `TryCreateDirect3D12`, `TryCreateMetal` |
| `GpuContext` | `RPF.Gpu` | class | A GPU device that SkiaSharp draws on. Use it from one thread. | `CreateSurface`, `Api`, `DeviceName`, `Dispose`, `Context` (`GRContext`, get only, surfaces made from it draw on the GPU) |
| `GpuApi` | `RPF.Gpu` | enum | The graphics API in use. | Values: `Vulkan`, `Direct3D12`, `Metal` |
| `IFrameRenderer` | `RPF.Rendering` | interface | Draws simple colored rectangles to a PNG, without a window. | `RenderPng`, `BackendName` |
| `SkiaFrameRenderer` | `RPF.Rendering.Skia` | class | The Skia version of `IFrameRenderer`, drawn on the processor. | `RenderPng` |
| `FrameRectangle` | `RPF.Rendering` | struct | A filled rectangle in pixels. | `X`, `Y`, `Width`, `Height`, `Color` |
| `FrameColor` | `RPF.Rendering` | struct | A color with red, green, blue and alpha bytes. | `Red`, `Green`, `Blue`, `Alpha` |

<details>
<summary><code>GpuContext</code> and <code>SkiaFrameRenderer</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `CreateSurface` | method | `SKSurface CreateSurface(int width, int height)` | Makes a drawing surface. `CreateSurface` throws `ObjectDisposedException` after `Dispose`. |
| `RenderPng` | method | `byte[] RenderPng(int width, int height, FrameColor background, ReadOnlySpan<FrameRectangle> rectangles)` | Draws rectangles to a PNG. `RenderPng` throws `ArgumentOutOfRangeException` for a bad or too large size and `ArgumentException` for a bad rectangle. `RenderPng` throws `InvalidOperationException` when Skia cannot encode the picture. |

</details>

> [!TIP]
> **`TryCreate` methods can return `null`.** This happens when no suitable GPU is found. Check the result and fall back to the processor.

## Helpers for WPF compatibility

| Type | Namespace | Kind | What it is for | Main members |
| --- | --- | --- | --- | --- |
| `DispatcherExtensions` | `System.Windows.Threading` | class | Older `Invoke` and `BeginInvoke` forms that take an `Action`. Prefer `Dispatcher.InvokeAsync`. `Invoke`, `BeginInvoke` and `InvokeAsync` on a `Dispatcher` throw `InvalidEnumArgumentException` for an unknown priority. | `Invoke`, `BeginInvoke` |
| `TaskExtensions` | `System.Windows.Threading` | class | Links a task to the dispatcher operation behind it. `DispatcherOperationWait` throws `NotSupportedException` for any other task. | `IsDispatcherOperationTask`, `DispatcherOperationWait` |
| `PresentationUIStyleResources` | `System.Windows.Documents` | class | An empty marker type that document viewer styles refer to. | |
| `UIAutomationClientSideProviders` | `UIAutomationClientsideProviders` | class | Lists helpers that add automation support to old Windows controls. | `ClientSideProviderDescriptionTable` |
| `NativeGeometry` | `RPF.Native` | class | Small geometry checks written in C#. | `Contains`, `AbiVersion`, `Capabilities` |

> [!IMPORTANT]
> **Limit: empty provider table.** `ClientSideProviderDescriptionTable` has no entries in RPF.

## Source generators

These [source generators](../reactive/packages.md) run during the build. You do not call these types.

| Type | Namespace | Kind | What it is for | Main members |
| --- | --- | --- | --- | --- |
| `RuntimeRegistrationGenerator` | `RPF.Aot.Generators` | class | Writes the registrations that Native AOT and trimming need. See [Native AOT and trimming](../platform/native-aot-and-trimming.md). | |
| `ObservableMembersGenerator` | `RPF.Reactive.Generators` | class | Writes the observables for properties and events. See [the reactive pages](../reactive/README.md). | |

## Reactive theme members

The `RPF.Reactive.Themes.*` packages add observables to the theme chrome elements. A **chrome** draws the frame of a control. The namespace is `Microsoft.Windows.Themes`. See [themes reference](themes.md).

| Type | Kind | What it is for | Main members | Packages |
| --- | --- | --- | --- | --- |
| `ButtonChromeObservables` | class | Observes `ButtonChrome`. | `ObserveRenderPressed`, `ObserveRenderMouseOver` | Aero, Aero2, Luna, Royale |
| `BulletChromeObservables` | class | Observes `BulletChrome`. | `ObserveIsChecked` | Aero, Aero2, Luna, Royale |
| `ListBoxChromeObservables` | class | Observes `ListBoxChrome`. | `ObserveBackground` | Aero, Aero2 |
| `ScrollChromeObservables` | class | Observes `ScrollChrome`. | `ObserveRenderPressed` | Aero, Aero2, AeroLite, Luna, Royale |
| `DataGridHeaderBorderObservables` | class | Observes `DataGridHeaderBorder`. | `ObserveSortDirection`, `ObserveIsPressed` | All six packages |
| `SystemDropShadowChromeObservables` | class | Observes `SystemDropShadowChrome`. | `ObserveColor`, `ObserveCornerRadius` | All six packages |
| `ClassicBorderDecoratorObservables` | class | Observes `ClassicBorderDecorator`. | `ObserveBorderStyle` | Classic |

## See also

- [RPF.Core, Platform and Viewport](rpf-core-and-platform.md)
- [Platform](../platform/README.md)
