# RPF, RPF.Presentation and RPF.CompiledBindings

[Docs](../README.md) > [API reference](README.md) > RPF, RPF.Presentation and RPF.CompiledBindings

These namespaces hold what RPF adds to the WPF framework library. WPF does not have these types. Most apps need none of them. Use them to replace a system service, to host RPF somewhere new, or to publish with Native AOT. Native AOT is a .NET publish option that compiles your app to machine code ahead of time.

[Portable-only API](../reactive/portable-only-api.md) teaches the extra members most apps use. For naming patterns, see [member conventions](member-conventions.md).

> [!IMPORTANT]
> **Limit: portable backend only.** These types do not exist when your app uses the `WindowsWpf` backend. See [Platforms](../platform/README.md).

## Choose a section

| You want to | Go to |
| --- | --- |
| Supply your own dialogs, spell checker or desktop settings | [Replaceable services](#replaceable-services) |
| Run RPF inside another frame loop or window system | [Start and host an app](#start-and-host-an-app) and [Window hosts](#window-hosts) |
| Show web pages | [Web browser](#web-browser) |
| Publish a trimmed or Native AOT app | [Native AOT registries](#native-aot-registries) |

## Replaceable services

A service is an object that does one job for the framework, such as showing a message box. RPF picks one for each system. To replace it, set the matching property on `PresentationRuntime` to your own object. Do this before the app uses it.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `PresentationRuntime` | static class | Holds the services, and lets a host report system events. | `MessageBoxService`, `FileDialogService`, `FolderDialogService`, `PrintDialogService`, `SpellCheckBackendFactory`, `SystemColorSource`, `NotifySystemSettingsChanged` |
| `IMessageBoxService` | interface | Shows a message box and waits for the answer. | `Show` |
| `IFileDialogService` | interface | Shows the Open or Save panel. | `Show(FileDialog, Window?, Func<string[], int, bool?, Func<string, bool>, Action<string>, bool>, CancellationToken)` returns `bool`. The macOS service throws `InvalidOperationException` off the main thread or for an incompatible owner. |
| `IFolderDialogService` | interface | Shows the folder picker. | `Show` |
| `ICancellableFolderDialogService` | interface | A folder picker that also notices when its owner window closes. | `Show` with a cancellation token |
| `IPrintDialogService` | interface | Shows the print dialog. | `Show` |
| `PrintDialogRequest` | sealed class | The choices given to the print dialog, and the answers it returns. | `PrintQueue`, `PrintTicket`, `PageRange`, `PageRangeSelection`, `MinPage`, `MaxPage`, and `CurrentPageEnabled`, `SelectedPagesEnabled` and `UserPageRangeEnabled`, which say which choices the user gets |
| `PrintDialogOutcome` | enum | How the print dialog ended. | Values: `Cancel`, `Print`, `Apply` |
| `ISpellCheckBackendFactory` | interface | Creates a spell checker for a text control. | `Create` |
| `ISpellCheckBackend` | interface | Checks and suggests words with the system's spell checker. | `CanCheck`, `IsCorrect`, `Suggest`, `IgnoreWord`, `AddCustomDictionary` |
| `ITaskbarItemBackend` | interface | Connects a window's taskbar item to the system taskbar or dock. | `Open` |
| `ITaskbarItemSession` | interface | Applies progress, overlays and buttons to one taskbar item. | `SetProgress`, `SetOverlay`, `SetDescription`, `SetThumbButtons`, `SetThumbnailClip`, `ThumbButtonClicked`, `ReapplyRequested` (apply everything again) |
| `IJumpListBackend` | interface | Connects the jump list, a menu of recent files and tasks on the taskbar. | `Begin`, `AddToRecent` |
| `IJumpListSession` | interface | Receives one jump list while you build it. | `AddCategory`, `AppendKnownCategories`, `Commit`, `RemovedItems` |
| `ISessionEndingBackend` | interface | Raises `Application.SessionEnding` when the user logs off or shuts down. | `Listen` |
| `IHighContrastSource` | interface | Says whether the user turned on high contrast. | `IsHighContrast` |
| `ICompiledComponentLoader` | interface | Loads compiled XAML into an existing object. | `LoadComponent` |
| `ICompiledRootLoader` | interface | Creates the root object of a compiled XAML resource. | `LoadRoot` |

<details>
<summary><code>PresentationRuntime</code> members: services you can replace</summary>

Each property defaults to `null`, which keeps the built-in behavior, unless its row says otherwise.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `MessageBoxService` | property | `static IMessageBoxService?` | Shows message boxes on systems that need your own. |
| `FileDialogService` | property | `static IFileDialogService?` | Supplies the open and save panels. Defaults to `null` before registration. |
| `FolderDialogService` | property | `static IFolderDialogService?` | Shows the folder picker. |
| `PrintDialogService` | property | `static IPrintDialogService?` | Shows the print dialog. With `null`, Windows shows its dialog and other systems show the RPF dialog. |
| `SpellCheckBackendFactory` | property | `static ISpellCheckBackendFactory?` | Creates the system spell checker. |
| `BrowserBackendFactory` | property | `static IBrowserBackendFactory?` | Creates web browser views. |
| `TaskbarItemBackend` | property | `static ITaskbarItemBackend?` | Connects taskbar items. `null` means the system has none. |
| `JumpListBackend` | property | `static IJumpListBackend?` | Connects jump lists. `null` means the system has none. |
| `SessionEndingBackend` | property | `static ISessionEndingBackend?` | Raises `Application.SessionEnding` from your session manager. |
| `SystemColorSource` | property | `static ISystemColorSource?` | Supplies system colors. RPF reads it on the thread that sets it. |
| `SystemMetricsSource` | property | `static ISystemMetricsSource?` | Supplies sizes and fonts. Setting it announces the values that differ. |
| `DesktopMetricsSource` | property | `static ISystemMetricsSource`, get only | The built-in metrics source, so yours can pass requests to it. |
| `HighContrastSource` | property | `static IHighContrastSource?` | Supplies the high contrast switch. |
| `HostFactory` | property | `static IPresentationHostFactory?` | Creates a window host for each window. |
| `ComponentLoader` | property | `static ICompiledComponentLoader?` | Loads compiled XAML into objects. |

</details>

<details>
<summary><code>PresentationRuntime</code> members: for hosts</summary>

A `null` argument throws `ArgumentNullException`.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `StartExternalApplication` | method | `static ApplicationSession (Application application)` | Starts an app that a browser or mobile frame loop drives. |
| `BeginApplicationConstruction` | method | `static ApplicationConstruction ()` | Starts creating the single `Application` through your factory. Throws `InvalidOperationException` if an application is active or the dispatcher is shutting down. |
| `ActivateApplication` | method | `static void (Application application)` | Makes a finished application the current one. |
| `ResizeWindow` | method | `static void (Window window, Size size)` | Tells a window its new client size. Throws `ArgumentOutOfRangeException` if a side is not finite or not above zero. |
| `PumpApplicationWindows` | method | `static void ()` | Processes the windows from inside a native event loop. |
| `PumpNativeModalDispatcher` | method | `static void (int maxOperations)`<br>`static void (int maxOperations, CancellationToken stopToken)`<br>`static void (int maxOperations, Action checkpoint, CancellationToken stopToken)` | Runs up to `maxOperations` queued items inside a native modal loop. |
| `DispatcherFrameDepth` | property | `static int`, get only | How deeply dispatcher loops are nested on this thread. |
| `IsDispatcherStopping` | property | `static bool`, get only | Says the dispatcher is shutting down. |
| `NotifySessionEnding` | method | `static bool (ReasonSessionEnding reason)` | Tells the app that the user is signing out or shutting down, and returns the answer of its handlers. |
| `WindowsApplicationHandlesSessionEnding` | property | `static bool`, get only | Says whether the app already watches Windows session ending. |
| `NotifySystemSettingsChanged` | method | `static void ()` | Tells RPF to read desktop settings again. |
| `CompleteFolderDialogSelection` | method | `static bool (OpenFolderDialog dialog, Func<bool> commit)` | Finishes an accepted folder choice after the platform saved its history. |

</details>

A spell checker that cannot check a language passes it to RPF's built-in checker. Disposing a jump list session without `Commit` throws the list away.

```csharp
using RPF.Presentation;

PresentationRuntime.MessageBoxService = new MyMessageBoxService();
```

### Desktop settings

`SystemColors`, `SystemParameters` and `SystemFonts` read these sources.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `ISystemColorSource` | interface | Supplies the desktop's colors. | `TryGetColor`. `PrefersLightColors` (`bool?`, default `null`) tells whether the desktop asks for light colors, and `ThemeMode.System` follows it. |
| `ISystemMetricsSource` | interface | Supplies sizes, times and fonts of the desktop. | `TryGetMetric`, `TryGetFont` |
| `SystemMetric` | enum | Names one numeric setting. | Values: listed in the blocks below the table |
| `SystemFontRole` | enum | Names one desktop font. | Values: `Caption`, `SmallCaption`, `Menu`, `Message`, `Status`, `Icon` |
| `SystemFontDescription` | record struct | Describes one desktop font. | `Family`, `Size`, `Weight`, `Style`, `IsUnderlined`, `IsStrikethrough` |
| `LinuxSystemColors` | static class | Reads GTK theme colors on Linux. | `Initialize` |

<details>
<summary><code>SystemMetric</code> values: screen and pointer</summary>

The type column gives the number of each value.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `PrimaryScreenWidth`, `PrimaryScreenHeight` | value | `0`, `1` | The size of the main screen. |
| `VirtualScreenLeft`, `VirtualScreenTop` | value | `2`, `3` | The corner of the area that covers all screens. |
| `VirtualScreenWidth`, `VirtualScreenHeight` | value | `4`, `5` | The size of that area. |
| `WorkAreaLeft`, `WorkAreaTop`, `WorkAreaWidth`, `WorkAreaHeight` | value | `6`, `7`, `8`, `9` | The part of the main screen not used by the taskbar or panels. |
| `FullPrimaryScreenWidth`, `FullPrimaryScreenHeight` | value | `10`, `11` | The client area of a full-screen window. |
| `MaximizedPrimaryScreenWidth`, `MaximizedPrimaryScreenHeight` | value | `12`, `13` | The size of a maximized window. |
| `DoubleClickTime` | value | `14` | The longest gap between two clicks of a double click, in milliseconds. |
| `DoubleClickWidth`, `DoubleClickHeight` | value | `15`, `16` | How far the second click may land from the first. |
| `MouseHoverTime` | value | `17` | How long the pointer rests before it counts as hovering, in milliseconds. |
| `MouseHoverWidth`, `MouseHoverHeight` | value | `18`, `19` | How far it may move while hovering. |
| `MinimumHorizontalDragDistance`, `MinimumVerticalDragDistance` | value | `20`, `21` | How far the pointer moves before a drag starts. |
| `WheelScrollLines` | value | `22` | Lines scrolled per wheel notch. |
| `SwapButtons` | value | `28` | Left and right buttons are swapped. |
| `IsMousePresent`, `IsMouseWheelPresent` | value | `29`, `30` | A mouse, and a wheel, are present. |
| `IsPenWindows`, `IsTabletPC` | value | `31`, `32` | An old pen system is present, or the computer is a tablet. |
| `CursorWidth`, `CursorHeight` | value | `45`, `46` | The size of the mouse pointer. |

</details>

<details>
<summary><code>SystemMetric</code> values: keyboard, menus and animation</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `KeyboardDelay` | value | `23` | The delay before a held key repeats, from 0 to 3. |
| `KeyboardSpeed` | value | `24` | How fast a held key repeats, from 0 to 31. |
| `KeyboardCues` | value | `25` | Always show access key underlines and focus outlines. |
| `CaretWidth` | value | `26` | The width of the text caret. |
| `CaretBlinkTime` | value | `27` | One caret blink in milliseconds, or 0 for no blink. |
| `MenuShowDelay` | value | `33` | The wait before a submenu opens, in milliseconds. |
| `MenuDropAlignment` | value | `44` | Menus line up on the right of their button. |
| `ClientAreaAnimation` | value | `34` | Elements are animated. |
| `MenuAnimation`, `ToolTipAnimation`, `ComboBoxAnimation` | value | `35`, `36`, `37` | Menus, tooltips and drop-down lists are animated. |
| `MenuFade`, `ToolTipFade`, `SelectionFade` | value | `38`, `39`, `40` | Fading is used for menus, tooltips and clicked items. |
| `ListBoxSmoothScrolling` | value | `41` | List boxes scroll smoothly. |
| `MinimizeAnimation` | value | `42` | Windows animate when minimized and restored. |
| `UIEffects` | value | `43` | Interface effects are on. |

</details>

<details>
<summary><code>SystemMetric</code> values: window and control sizes</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `IconWidth`, `IconHeight` | value | `47`, `48` | The size of a normal icon. |
| `SmallIconWidth`, `SmallIconHeight` | value | `49`, `50` | The size of a title bar icon. |
| `WindowCaptionHeight` | value | `51` | The height of the title bar. |
| `WindowCaptionButtonWidth`, `WindowCaptionButtonHeight` | value | `52`, `53` | The size of a title bar button. |
| `SmallWindowCaptionButtonWidth`, `SmallWindowCaptionButtonHeight` | value | `54`, `55` | The size of a button on a small title bar. |
| `FixedFrameHorizontalBorderHeight`, `FixedFrameVerticalBorderWidth` | value | `56`, `57` | The edges of a window that cannot be resized. |
| `ResizeFrameHorizontalBorderHeight`, `ResizeFrameVerticalBorderWidth` | value | `58`, `59` | The edges of a resizable window. |
| `ThickHorizontalBorderHeight`, `ThickVerticalBorderWidth` | value | `60`, `61` | Thick 3D edges. |
| `ThinHorizontalBorderHeight`, `ThinVerticalBorderWidth` | value | `62`, `63` | Thin edges. |
| `HorizontalScrollBarButtonWidth`, `HorizontalScrollBarHeight`, `HorizontalScrollBarThumbWidth` | value | `64`, `65`, `66` | The parts of a horizontal scroll bar. |
| `VerticalScrollBarButtonHeight`, `VerticalScrollBarThumbHeight`, `VerticalScrollBarWidth` | value | `67`, `68`, `69` | The parts of a vertical scroll bar. |
| `BorderWidth`, `ScrollWidth`, `ScrollHeight` | value | `70`, `71`, `72` | The border and scroll bar sizes of the window frame. |
| `CaptionWidth`, `CaptionHeight` | value | `73`, `74` | The size of the title bar button area in the window frame. |
| `SmallCaptionWidth`, `SmallCaptionHeight` | value | `75`, `76` | The same for a small title bar. |
| `MenuWidth`, `MenuHeight` | value | `77`, `78` | The size of a menu bar button. |

</details>

Lengths in `SystemMetric` are in device-independent units, which are 1/96 of an inch.

> [!NOTE]
> **Make a metrics source thread-safe.** Any thread can use it. When your colors change, call `PresentationRuntime.NotifySystemSettingsChanged`.

Call `LinuxSystemColors.Initialize` on the UI thread before you create windows.

## Start and host an app

Desktop apps start through `Application.Run`. Use these types only when another system owns the frame loop, such as a browser or a mobile system.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `ApplicationSession` | sealed class | Runs an app one frame at a time. Get one from `PresentationRuntime.StartExternalApplication`. | `Pump`, `Shutdown`, `Dispose`, `Sequencer`, `Dispatcher` (the UI dispatcher), `ExitCode` |
| `ApplicationConstruction` | sealed class | Creates an `Application` through your factory and cleans up if activation fails. `Create` throws `InvalidOperationException` when an application already exists or was started, or the factory returns one it cannot use. | `Create`, `Application`, `CleanupFailure` |

A sequencer is an object that schedules reactive work. `ApplicationSession.Sequencer` schedules it on the UI thread.

## Window hosts

A window host is the object that owns one real window of the operating system. RPF supplies a host for each system. Write one only to bring RPF to a new window system.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `IPresentationHostFactory` | interface | Creates the host for each `Window`. | `Create` |
| `IHiddenWindowHostFactory` | interface | Creates a window before it is shown. | `CreateHidden` |
| `IWindowHost` | interface | The basic window. | `Show`, `Pump`, `Invalidate`, `IsOpen`, `Topmost` |
| `IPresentationEventLoop` | interface | Waits for input and app work together. | `SupportsEventWait` (whether waiting works here), `WaitForPresentationWork`, `SignalPresentationWork` |

A host implements the interfaces below only for the features its system has. RPF checks for each one.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `IActiveWindowHost` | interface | Reports whether the window is active. | `IsActive` |
| `IWindowStateHost` | interface | Minimizes, maximizes and moves the window. | `NativeWindowState`, `SetNativeWindowState`, `BeginNativeMove` |
| `IWindowResizeHost` | interface | Accepts a new window size. | `RequestSize` |
| `IWindowPlacementHost` | interface | Reads and sets the window position. | `TryGetNativeBounds`, `SetNativePosition`, `RequestNativeClientSize`, `TryGetWorkArea`, `TryGetPointerWorkArea` |
| `IWindowIconHost` | interface | Shows the window icon. | `SetNativeIcon` |
| `IWindowChromeHost` | interface | Follows the window style and resize mode. | `UpdateNativeChrome` |
| `IWindowChromeFrameHost` | interface | Reports the size of the system frame that stays on custom window edges. | `GetNonClientFrameBorder` |
| `IWindowBackdropHost` | interface | Draws a backdrop and a dark title bar. | `IsBackdropSupported`, `SetBackdrop`, `SetImmersiveDarkMode` |
| `WindowBackdropKind` | enum | Picks the backdrop. | Values: `Auto`, `None`, `MainWindow`, `TransientWindow`, `TabbedWindow` |
| `ICursorWindowHost` | interface | Shows a mouse cursor over the window. | `SetCursor` |
| `IMouseCaptureWindowHost` | interface | Sends all mouse input to the window while you drag. | `SupportsMouseCapture`, `TryCaptureMouse`, `ReleaseMouseCapture` |
| `IPopupWindowHost` | interface | Places menus and other popups on the screen. | `ConfigurePopup`, `CoordinateSpace`, `WorkArea`, `ClientOrigin`, `TryGetMonitor`, `TryGetPointerPosition`, `TryGetCursorSize` |
| `PopupCoordinateSpace` | enum | Says what popup positions are measured from. | Values: `Screen`, `OwnerClient` |
| `ITextInputWindowHost` | interface | Talks to the system's input method. | `SetTextInputEnabled`, `SetTextInputMode`, `SetTextInputCursorRectangle`, `SetTextInputSurroundingText`, `ResetTextInput`, `ReconvertSelection` |
| `IHwndMessageHookWindowHost` | interface | Offers window messages to a message hook. | `SetMessageHook` |
| `IWin32WindowHost` | interface | Exposes the Windows window handle. | `WindowHandle` |
| `IWin32WindowOwnerHost` | interface | Sets the owner window on Windows. | `SetOwner` |
| `IX11DialogParentHost` | interface | Identifies an X11 window as a dialog parent. | `X11WindowId`, `X11DisplayName` |
| `IWaylandDialogParentHost` | interface | Shares a Wayland window as a dialog parent. | `TryExportDialogParent` |
| `IDialogModalHost` | interface | Stops the user closing a dialog's owner. | `EnterDialogModal` |
| `IDialogInputModalHost` | interface | Blocks input to a dialog's owner. | `EnterDialogInputModal` |
| `IDialogOwnerFocusHost` | interface | Says whether the window has keyboard focus. | `HasDialogOwnerFocus` |
| `INativeChildWindowHost` | interface | Puts native child windows inside the window, for `HwndHost`. | `AttachChildWindow`, `SetChildBounds`, `SetChildVisible`, `DetachChildWindow`, and the members in the block below |
| `NativeChildAttachResult` | enum | How attaching a child window went. | Values: `Attached`, `NotAWindow`, `NotAChildWindow`, `WrongParent` |

<details>
<summary><code>INativeChildWindowHost</code> members</summary>

Call these on the UI thread.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `SupportsNativeChildWindows` | property | `bool`, get only | Says whether the window can hold child windows now. |
| `ChildParentHandle` | property | `nint`, get only | The parent handle that `HwndHost` receives, or zero with no native window. |
| `AttachChildWindow` | method | `NativeChildAttachResult (nint child, HwndSourceHook? messageHook)` | Makes your window a child. The result says why it failed. |
| `DetachChildWindow` | method | `void (nint child)` | Hides and removes the child, without destroying it. |
| `SetChildBounds` | method | `void (nint child, int x, int y, int width, int height)` | Moves and resizes the child, in pixels. |
| `SetChildVisible` | method | `void (nint child, bool visible)` | Shows or hides the child. |
| `SetChildClip` | method | `void (nint child, int x, int y, int width, int height)` | Shows only part of the child. |
| `ClearChildClip` | method | `void (nint child)` | Shows the whole child again. |
| `SetChildEnabled` | method | `void (nint child, bool enabled)` | Turns input to the child on or off. |
| `FocusChild` | method | `bool (nint child)` | Gives the child the keyboard. |
| `ChildHasFocus` | method | `bool (nint child)` | Says whether the child, or a window in it, has the keyboard. |
| `IsChildWindow` | method | `bool (nint child)` | Says whether a handle is still a live child. |
| `TryGetChildSize` | method | `bool (nint child, out int width, out int height)` | Reads the size of the child. |

</details>

<details>
<summary>An <code>HwndHost</code> override that throws</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `HwndHost.RegisterKeyboardInputSinkCore` | protected method | `(IKeyboardInputSink sink)` → `IKeyboardInputSite` | Registers a child keyboard sink. Throws `ArgumentException` when the sink is already registered. |

</details>

X11 and Wayland are the two common ways Linux shows windows. A native window is one that the operating system owns, outside RPF's drawing.

> [!NOTE]
> **Child handles differ by system.** It is a window handle on Windows, a view pointer on macOS and a surface ID on Wayland.

### Report input to the framework

A host calls these to tell RPF what happened in its window.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `WindowPointerRouter` | static class | Reports mouse activity and lost capture. | `SourceActivated`, `PointerLeft`, `CaptureCanceled`, `SourceDeactivated` |
| `WindowCursorRouter` | static class | Shows the cursor of the element under the pointer. | `UpdateCursor` |
| `PopupPresentationRuntime` | static class | Places popups and closes them when the user clicks elsewhere. | `TryGetPopupBounds`, `NotifyPointerPressed`, `NotifyPointerMoved`, `NotifyPointerExited`, `NotifyWindowDeactivated` |
| `WindowStartupPlacement` | static class | Works out where a new window opens. | `TryCalculate` |
| `WindowChromeHitTester` | static class | Says which part of a custom window a point is on. `HitTest` throws `ArgumentException` when the input element at the point is not a `DependencyObject`. | `HitTest` |
| `WindowChromeRegion` | enum | The part of the window. | Values: `Client`, `Caption`, `ResizeBorder` |

The caption is the title bar area that the user drags to move the window.

## Text input

An input method is the system tool that turns key presses into text, such as for Chinese or Japanese. The preedit is the text it shows while you are still typing a word. See [Text input](../platform/text-input-and-ime.md).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `ImeCompositionRouter` | sealed class | Turns input method messages into WPF text composition events. `SetPreedit` and `Complete` throw `AggregateException` when an error and the cleanup after it both fail. `DeleteSurroundingText` throws `ArgumentOutOfRangeException` for a negative count. | `SetPreedit`, `Commit`, `Complete`, `Cancel`, `DeleteSurroundingText`, `IsComposing`, `Target` (the element being typed into) |
| `ImePreeditRun` | record struct | One marked part of the preedit text. | `Start`, `Length`, `Style`, `UnderlineArgb`, `BoldUnderline` |
| `ImePreeditStyle` | enum | How to draw that part. | Values: `Input`, `TargetConverted`, `Converted`, `TargetNotConverted`, `InputError`, `FixedConverted`, `Dashed`, `Squiggle` |
| `TextInputMode` | record struct | What the focused control asks of the input method. | `State`, `ConversionMode`, `SentenceMode`, `Hints` |
| `TextInputPurpose` | enum | What kind of text a control takes. | Values: `Normal`, `Digits`, `Number`, `Phone`, `Url`, `Email`, `Password`, `Alpha`, `Name`, `Pin`, `Date`, `Time`, `DateTime` |
| `TextInputHints` | enum | Extra wishes, such as spell checking or capital letters. | Values: `None`, `Completion`, `Spellcheck`, `AutoCapitalization`, `Lowercase`, `Uppercase`, `Titlecase`, `HiddenText`, `SensitiveData`, `Latin`, `Multiline` |
| `TextInputReports` | static class | Handles dead keys and Alt plus number pad entry. | `ProcessText`, `CompleteDeadKeyComposition`, `HasDeadKeyComposition`, `IsAltNumpadEnabled`, `IsHexNumpadEnabled` (Alt plus hexadecimal numbers) |

A dead key is a key that adds an accent to the next letter. Alt plus number pad entry is on by default only on Windows.

## Web browser

`WebBrowser` needs an engine to show pages. An engine backend is the object that runs the web page. See [Web browser](../controls/web-browser.md) and [Web browser engine](../platform/web-browser-engine.md).

### Members added to `WebBrowser`

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `WebBrowserExtensions` | static class | Attaches an engine and drives it. | `AttachBackend`, `PumpBrowser`, `GetBrowserFrame`, `SetBrowserDeviceScale`, `TrySendBrowserPointer` |
| `WebBrowserDialogExtensions` | static class | Handles page dialogs such as `alert`. | `SetBrowserDialogHandler` |
| `WebBrowserPopupExtensions` | static class | Handles new windows that a page opens. | `SetBrowserNewWindowPolicy`, `TryTakeBrowserPopup`, `ObserveBrowserClosure` |

A page cannot open new windows until you call `SetBrowserNewWindowPolicy(true)`.

> [!WARNING]
> **Watch out: dialog handler rules.** The page controls the dialog text, so do not trust it. The handler must not navigate, run scripts or dispose the browser. With no handler, confirm and prompt dialogs are canceled.

### Write an engine backend

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `IBrowserBackendFactory` | interface | Creates one browser view. | `CreateBackend` |
| `IBrowserBackend` | interface | One view of an engine. | `Navigate`, `GoBack`, `InvokeScript`, `Resize`, `Frame`, `Pump` |
| `IBrowserDialogBackend` | interface | A backend that supports page dialogs. | `DialogHandler` |
| `IBrowserPopupBackend` | interface | A backend that supports new windows. | `AllowNewWindows`, `TryTakePopup`, `IsClosed`, `ClosedStates` (an observable of the closed state) |
| `IBrowserRuntimeLifetime` | interface | Shuts down an engine shared by several views. | `Identity`, `Shutdown` |
| `IBrowserRuntimeLifetimeProvider` | interface | A backend that exposes that shared engine. | `RuntimeLifetime` |

<details>
<summary><code>IBrowserBackend</code> members</summary>

Your engine implements these, so it decides what each one throws. RPF calls them on the UI thread.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Navigate` | method | `void (BrowserNavigationRequest request)` | Loads an address without raising `Navigating` again. |
| `NavigateToString` | method | `void (string text)` | Loads HTML text. |
| `NavigateToStream` | method | `void (Stream stream)` | Loads HTML from a stream that stays yours. |
| `Refresh` | method | `void (bool noCache)` | Loads the page again. `noCache` skips the cache. |
| `GoBack`, `GoForward` | method | `void ()` | Moves through history. |
| `CanGoBack`, `CanGoForward` | property | `bool`, get only | Says whether history has a page there. |
| `Source` | property | `Uri?`, get only | The address of the last finished move. |
| `Document` | property | `object?`, get only | The page object of the engine. It throws if the engine has none. |
| `ObjectForScripting` | property | `object?` | A host object that page script can call, if the engine supports it. |
| `InvokeScript` | method | `object? (string scriptName, object[] arguments)` | Calls a global script function and returns its result. |
| `Frame` | property | `ImageSource?`, get only | The latest picture of the page. |
| `Resize` | method | `void (Size size, double scale)` | Sets the view size and screen scale. |
| `Pump` | method | `void ()` | Lets the engine work and then raises waiting events. |
| `SendKey` | method | `bool (BrowserKeyEvent input)` | Sends a key press or release. |
| `SendText` | method | `bool (string text)` | Sends typed text. |
| `SendPointer` | method | `void (BrowserPointerEvent input)` | Sends a mouse or touch action. |
| `SendWheel` | method | `bool (BrowserWheelEvent input)` | Sends a wheel turn. |
| `SetFocus` | method | `void (bool focused)` | Gives or removes focus. |
| `Navigating` | event | `EventHandler<BrowserNavigatingEventArgs>?` | The page is about to move, and you can cancel. |
| `Navigated` | event | `EventHandler<BrowserNavigationEventArgs>?` | The move happened. |
| `LoadCompleted` | event | `EventHandler<BrowserNavigationEventArgs>?` | The page finished loading. |
| `FrameChanged` | event | `EventHandler?` | The picture changed. |

</details>

Call all backend members on the UI thread.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `BrowserNavigationRequest` | sealed class | A page to load, with any posted data. | `Uri`, `TargetFrameName`, `PostData`, `AdditionalHeaders` |
| `BrowserNavigatingEventArgs` | sealed class | A page is about to load. You can cancel it. | `Uri`, `NavigationMode`, `Cancel` |
| `BrowserNavigationEventArgs` | sealed class | A page was loaded. | `Uri` |
| `BrowserDialogRequest` | record | The dialog a page asks for. | `Kind`, `Message`, `DefaultValue` |
| `BrowserDialogResponse` | record struct | Your answer to the dialog. | `Accepted`, `Text` |
| `BrowserDialogKind` | enum | The type of dialog. | Values: `None`, `Alert`, `Confirm`, `Prompt` |
| `BrowserKeyEvent` | record struct | A key press or release sent to the page. | `Key`, `IsPressed`, `IsRepeat`, `LogicalKey`, `Modifiers` |
| `BrowserPointerEvent` | record struct | A mouse or touch action sent to the page. | `Action`, `Position`, `Button`, `Modifiers` |
| `BrowserPointerAction` | enum | The pointer action. | Values: `Pressed`, `Moved`, `Released`, `Leave`, `Canceled` |
| `BrowserWheelEvent` | record struct | A mouse wheel turn sent to the page. | `Delta`, `Position`, `IsHorizontal`, `Modifiers` |

## ActiveX controls

ActiveX is an old Windows technology for reusable controls. Avoid it in new apps. These types support `ActiveXHost` for old code.

> [!IMPORTANT]
> **Limit: Windows only.** Only the Windows backend registers a provider. Without one, hosting a control throws `PlatformNotSupportedException`.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `ActiveXControls` | static class | Holds the provider that creates controls. | `Provider` |
| `IActiveXControlProvider` | interface | Creates a control from its class ID. | `CreateControl` |
| `IActiveXControl` | interface | A control that the host drives. | `Run`, `DoVerb`, `InPlaceDeactivate`, `SetObjectRects` |
| `IActiveXControlOwner` | interface | What a control asks of its host. | `Bounds`, `State`, `ParentHandle`, `ControlHandle`, `AttachWindow` |
| `ActiveXBounds` | record struct | A rectangle in screen pixels, given by its edges. | `Left`, `Top`, `Right`, `Bottom`, `IsEmpty` |
| `ActiveXHostState` | enum | How far a control has started. | Values: `None`, `Loaded`, `Running`, `InPlaceActive`, `UIActive`, `Open` |

<details>
<summary><code>IActiveXControl</code> members</summary>

The control provider implements these. They follow the ActiveX rules for starting and placing a control.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Run` | method | `void ()` | Starts the control. |
| `DoVerb` | method | `int (int verb, nint parentWindow, ActiveXBounds bounds)` | Asks the control to do an action, such as open. |
| `InPlaceDeactivate` | method | `void ()` | Deactivates the control where it sits. |
| `UIDeactivate` | method | `int ()` | Removes the control's own interface. |
| `SetObjectRects` | method | `void (ActiveXBounds bounds)` | Sets where the control is and what shows. |
| `SetClientSite` | method | `void (bool attach)` | Gives or removes the host connection. |
| `NeedsClientSiteFirst` | property | `bool`, get only | The control wants that connection before it starts. |
| `IsWindowless` | property | `bool`, get only | The control has no window of its own. |
| `GetWindow` | method | `int (out nint window)` | Returns the window of the control. |
| `SetWindowParent` | method | `void (nint window, nint parent)` | Puts the control window inside the host window. |
| `StartEvents` | method | `void ()` | Listens for property changes of the control. |
| `StopEvents` | method | `void ()` | Stops listening. |
| `TranslateAccelerator` | method | `bool (ref MSG message)` | Offers a keyboard message to the control. |

</details>

## Native AOT registries

These types are in the `RPF` namespace. Trimming is a publish step that removes code the app seems not to use. Some WPF features find types at run time, so trimming can remove them. A registry is a list where you name those types to keep them. See [Native AOT and trimming](../platform/native-aot-and-trimming.md).

RPF's source generator registers many types for you. A source generator is a tool that writes code while your project builds. Register a type yourself when the generator cannot see it.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `CollectionViewTypeRegistry` | static class | Keeps the collection and item types that views use, for example to add a new item. | `RegisterCollectionType`, `RegisterItemType`, `ReflectionFallbackEnabled` |
| `BindingListFilterRegistry` | static class | Supplies the filter for a binding list view when fallback is off. | `Register<T>` |
| `DataGridEnumValuesRegistry` | static class | Holds enum values for columns that a `DataGrid` creates. | `DynamicCodeFallbackEnabled` |
| `DataGridEnumValuesRegistration<TEnum>` | static class | Registers one enum for those columns. | `Register` |
| `FrameworkElementFactoryTypeRegistry` | static class | Keeps constructors for templates built in code. | `Register` |
| `GridViewColumnHeaderTypeRegistry` | static class | Keeps your column header types for dragging columns. | `Register` |
| `TextElementSplitTypeRegistry` | static class | Keeps your `Run` and `Span` types so editing can split them. | `Register` |

Reflection is .NET code that looks up types and members while the app runs. A fallback uses reflection when a type was not registered. Trimmed and Native AOT apps turn fallbacks off.

```csharp
using RPF;

DataGridEnumValuesRegistration<Priority>.Register();
CollectionViewTypeRegistry.RegisterItemType(typeof(TodoItem));
```

> [!WARNING]
> **Watch out: missing filter registration.** With reflection fallback off, register a binding list type before you set `CustomFilter` on its view.

> [!NOTE]
> **Register custom column header types.** An unregistered one drags as a plain `GridViewColumnHeader`.

## Compiled XAML and bindings

The build uses these types when it compiles your XAML. You rarely call them. [Compiled bindings](../data/compiled-bindings.md) teaches the binding types. A compiled binding reads your object with normal C# code instead of reflection.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `CompiledBinding` | static class | Creates compiled bindings and finds resources for them. `FindResource` throws `ResourceReferenceKeyNotFoundException` for a missing key. | `Create`, `FindResource` |
| `CompiledBinding<TValue>` | sealed class | The binding definition that you give to a property. | `Mode`, `Source`, `Converter`, `UpdateSourceTrigger` |
| `CompiledBindingExpression<TValue>` | sealed class | The live copy of a compiled binding on one element. | Inherited `BindingExpressionBase` members |
| `CompiledRoots` | static class | Finds compiled windows and pages by file path, without reflection. `Register` throws `ArgumentException` for an empty name or path. | `Register` |
| `CompiledCommandResolver` | static class | Turns a command name written in XAML into a command. `Resolve` throws `XamlParseException` when the text does not name a command. | `Resolve` |

The compiler registers your own roots. A library with compiled XAML calls `CompiledRoots.Register` for its roots.
