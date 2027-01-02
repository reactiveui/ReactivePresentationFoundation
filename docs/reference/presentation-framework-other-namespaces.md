# Other PresentationFramework namespaces

[Docs](../README.md) > [API reference](README.md) > Other PresentationFramework namespaces

This page lists the types of smaller namespaces in the `PresentationFramework` assembly. For naming patterns, see [member conventions](member-conventions.md). They cover page navigation, the taskbar, file dialogs, native interop and diagnostics. Each section links to the page that teaches the feature.

The limits on this page describe the `Portable` backend.

## System.Windows.Navigation

Navigation means moving between pages inside a window, much like a web browser. A journal is the history of pages that makes Back and Forward work. See [navigation](../fundamentals/navigation.md) and [Frame and Page](../controls/frame-and-page.md).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `NavigationWindow` | class | Is a window with built-in Back and Forward buttons. | `Navigate`, `GoBack`, `GoForward`, `Source`, `CurrentSource` (what is shown now), `ShowsNavigationUI`, `BackStack`, `ForwardStack`, `AddBackEntry`, `SandboxExternalContent` (sandboxes loose XAML from outside the app) |
| `NavigationService` | class | Moves a frame or window between pages. | `Navigate`, `GoBack`, `CanGoBack`, `Refresh`, `StopLoading`, `CurrentSource` (what is shown now), `AddBackEntry` (saves your own state in history), `GetNavigationService` |
| `NavigationUIVisibility` | enum | Says when a frame shows its Back and Forward buttons. | Values: `Automatic`, `Visible`, `Hidden` |
| `JournalOwnership` | enum | Says whether a frame keeps its own history. | Values: `Automatic`, `OwnsJournal`, `UsesParentJournal` |
| `JournalEntry` | class | Is one item in the history. | `Name`, `Source`, `CustomContentState`, `SetKeepAlive` (`KeepAliveProperty`), `SetName` |
| `JournalEntryPosition` | enum | Says where an item sits compared with the current page. | Values: `Back`, `Current`, `Forward` |
| `JournalEntryListConverter` | class | Builds the list for a history menu. | `Convert`; `ConvertBack` does nothing (it returns `Binding.DoNothing`) |
| `JournalEntryUnifiedViewConverter` | class | Joins the back and forward lists for one menu. | `Convert`, `GetJournalEntryPosition` and `SetJournalEntryPosition` (`JournalEntryPositionProperty`); `ConvertBack` does nothing (it returns `Binding.DoNothing`) |
| `CustomContentState` | class | Is your record of page state to restore on Back. | `JournalEntryName`, `Replay` |
| `IProvideCustomContentState` | interface | Lets a page give its state when you leave it. | `GetContentState` |
| `PageFunction<T>` | class | Is a page that returns a result to the page that opened it. | `Return` |
| `PageFunctionBase` | class | Is the base of `PageFunction<T>`. | `RemoveFromJournal`, `Start` (protected: called when the page is opened; does nothing by default) |
| `ReturnEventArgs<T>` | class | Holds the returned result. | `Result` |
| `ReturnEventHandler<T>` | delegate | Handles `PageFunction<T>.Return`. | Takes the sender and a `ReturnEventArgs<T>` |

<details>
<summary><code>NavigationWindow</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Source` | property | `Uri` | The address of the page shown. The default is `null`. |
| `ShowsNavigationUI` | property | `bool` | Shows the Back and Forward buttons. The default is `true`. |
| `SandboxExternalContent` | property | `bool` | Sandboxes loose XAML from outside the app. The default is `false`. |

</details>

<details>
<summary><code>JournalEntry</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Name` | attached property | `string` on `DependencyObject` | The name shown for the entry in the history. The default for `Name` is an empty string. |

</details>

### Navigation events

These types hold the facts about each step of a navigation.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `NavigatingCancelEventArgs` | class | Lets you cancel before a page changes. | `Cancel`, `Uri`, `NavigationMode`, `ExtraData`, `Content`, `Navigator` (the frame or window), `ContentStateToSave`, `TargetContentState`, `WebRequest`, `IsNavigationInitiator` |
| `NavigatingCancelEventHandler` | delegate | Handles `Navigating`. | Takes the sender and the arguments |
| `NavigationMode` | enum | Says what kind of move is happening. | Values: `New`, `Back`, `Forward`, `Refresh` |
| `NavigationEventArgs` | class | Describes a finished step. | `Content`, `Uri`, `ExtraData`, `IsNavigationInitiator`, `Navigator`, `WebResponse` |
| `NavigatedEventHandler` | delegate | Handles `Navigated`. | Takes the sender and a `NavigationEventArgs` |
| `LoadCompletedEventHandler` | delegate | Handles `LoadCompleted`. | Takes the sender and a `NavigationEventArgs` |
| `NavigationStoppedEventHandler` | delegate | Handles `NavigationStopped`. | Takes the sender and a `NavigationEventArgs` |
| `NavigationProgressEventArgs` | class | Reports how much has downloaded. | `BytesRead`, `MaxBytes`, `Uri`, `Navigator` |
| `NavigationProgressEventHandler` | delegate | Handles `NavigationProgress`. | Takes the sender and the arguments |
| `NavigationFailedEventArgs` | class | Describes a failed step. | `Exception`, `Handled`, `Uri`, `ExtraData`, `Navigator`, `WebRequest`, `WebResponse` |
| `NavigationFailedEventHandler` | delegate | Handles `NavigationFailed`. | Takes the sender and the arguments |
| `FragmentNavigationEventArgs` | class | Describes a jump to a named spot in a page. | `Fragment`, `Handled`, `Navigator` |
| `FragmentNavigationEventHandler` | delegate | Handles `FragmentNavigation`. | Takes the sender and the arguments |
| `RequestNavigateEventArgs` | class | Holds the address of a clicked link. | `Uri`, `Target` |
| `RequestNavigateEventHandler` | delegate | Handles `Hyperlink.RequestNavigate`. | Takes the sender and the arguments |

> [!IMPORTANT]
> **Limit: BAML and web pages.** Navigating to a compiled BAML page needs the loader from `RPF.Baml`. Web pages need the web browser feature.

## System.Windows.Shapes

These are the elements that draw a shape. [Shapes](../graphics/shapes.md) teaches them.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `Shape` | abstract class | The base class of every shape element. It holds the fill and the outline. | `Fill`, `Stroke`, `StrokeThickness`, `Stretch` |
| `Ellipse` | class | An oval or a circle that fills its `Width` and `Height`. | The `Shape` members |
| `Rectangle` | class | A rectangle, with rounded corners if you ask. | `RadiusX`, `RadiusY` |
| `Line` | class | One straight line between two points. | `X1`, `Y1`, `X2`, `Y2` |
| `Polyline` | class | Joined straight lines through a list of points. The shape stays open. | `Points`, `FillRule` |
| `Polygon` | class | Joined straight lines through a list of points. The last point joins the first. | `Points`, `FillRule` |
| `Path` | class | Any outline, given as a geometry. | `Data` |

<details>
<summary><code>Shape</code> members</summary>

Every shape has these members.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Fill` | property | `Brush?` | The brush that paints the inside. The default is `null`, which paints nothing. |
| `Stroke` | property | `Brush?` | The brush that paints the outline. The default is `null`, which draws no outline. |
| `StrokeThickness` | property | `double` | The width of the outline. The default is `1`. |
| `Stretch` | property | `Stretch` | How the shape grows to fill its space. The default is `None`, and `Fill` for `Rectangle` and `Ellipse`. |
| `StrokeDashArray` | property | `DoubleCollection?` | The lengths of the dashes and gaps, measured in outline widths. The default is empty, which draws a solid line. |
| `StrokeDashOffset` | property | `double` | How far into the dash pattern the outline starts. The default is `0`. |
| `StrokeDashCap` | property | `PenLineCap` | The shape at both ends of each dash. The default is `Flat`. |
| `StrokeStartLineCap` | property | `PenLineCap` | The shape at the start of an open outline. The default is `Flat`. |
| `StrokeEndLineCap` | property | `PenLineCap` | The shape at the end of an open outline. The default is `Flat`. |
| `StrokeLineJoin` | property | `PenLineJoin` | The shape of each corner. The default is `Miter`, a sharp point. |
| `StrokeMiterLimit` | property | `double` | How long a sharp corner can grow before it is cut flat. The default is `10`. |
| `RenderedGeometry` | property | `Geometry` | Read-only. The outline the shape draws, after `Stretch` is applied. |
| `GeometryTransform` | property | `Transform` | Read-only. The transform that `Stretch` applies to the outline. It is the identity transform when nothing is stretched. |
| `DefiningGeometry` | property | `Geometry` | Protected. A derived shape returns its outline here, before stretch and stroke. |

</details>

<details>
<summary>Members of the other shapes</summary>

| Type | Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- | --- |
| `Rectangle` | `RadiusX`, `RadiusY` | property | `double` | The size of the rounded corners across and down. The default of each is `0`. |
| `Line` | `X1`, `Y1` | property | `double` | The start point of the line. The default of each is `0`. |
| `Line` | `X2`, `Y2` | property | `double` | The end point of the line. The default of each is `0`. |
| `Polyline`, `Polygon` | `Points` | property | `PointCollection` | The corners, in order. |
| `Polyline`, `Polygon` | `FillRule` | property | `FillRule` | Decides which enclosed areas count as inside when lines cross. The default is `EvenOdd`. Any value other than `EvenOdd` or `Nonzero` throws `ArgumentException`. |
| `Path` | `Data` | property | `Geometry?` | The outline to draw. The default for `Data` is `null`. |

</details>

## System.Windows.Shell

The shell is the part of the operating system with the taskbar, dock and window frame.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `TaskbarItemInfo` | class | Shows progress and extras on your taskbar entry. Set it on `Window.TaskbarItemInfo`. | `ProgressState`, `ProgressValue`, `Overlay`, `Description`, `ThumbButtonInfos`, `ThumbnailClipMargin` (the part of the window the preview shows) |
| `TaskbarItemProgressState` | enum | Chooses the look of the progress bar. | Values: `None`, `Indeterminate`, `Normal`, `Error`, `Paused` |
| `ThumbButtonInfo` | class | Is a button on the window preview in the Windows taskbar. | `Command`, `CommandParameter`, `CommandTarget`, `ImageSource`, `Description`, `Click`, `IsEnabled`, `IsInteractive`, `IsBackgroundVisible`, `DismissWhenClicked`, `Visibility` |
| `ThumbButtonInfoCollection` | class | Holds those buttons. | `Add` |
| `JumpList` | class | Is the menu on the taskbar or dock icon. | `JumpItems`, `Apply`, `ShowRecentCategory`, `ShowFrequentCategory` (Limit: Windows only), `AddToRecentCategory`, `SetJumpList`, `BeginInit`, `EndInit`, `JumpItemsRejected`, `JumpItemsRemovedByUser` |
| `JumpItem` | class | Is the base of menu entries. | `CustomCategory` |
| `JumpTask` | class | Is an entry that starts a program. | `Title`, `Description`, `ApplicationPath`, `Arguments`, `WorkingDirectory`, `IconResourcePath`, `IconResourceIndex` (which icon in that file) |
| `JumpPath` | class | Is an entry for a file. | `Path` |
| `JumpItemRejectionReason` | enum | Says why the system refused an entry. | Values: `None`, `InvalidItem`, `NoRegisteredHandler`, `RemovedByUser` |
| `JumpItemsRejectedEventArgs` | class | Holds the refused entries. | `RejectedItems`, `RejectionReasons` |
| `JumpItemsRemovedEventArgs` | class | Holds entries the user removed. | `RemovedItems` |
| `WindowChrome` | class | Adds caption and resize areas to a window you draw yourself. | `CaptionHeight`, `ResizeBorderThickness`, `GlassFrameThickness`, `CornerRadius` (rounded window corners), `GlassFrameCompleteThickness` (glass over the whole window), `SetWindowChrome` (`WindowChromeProperty`), `SetIsHitTestVisibleInChrome` (`IsHitTestVisibleInChromeProperty`), `SetResizeGripDirection` (`ResizeGripDirectionProperty`) |
| `NonClientFrameEdges` | enum | Chooses which frame edges the system still draws. | Values: `None`, `Left`, `Top`, `Right`, `Bottom` |
| `ResizeGripDirection` | enum | Says which way an element resizes the window when dragged. | Values: `None`, `TopLeft`, `Top`, `TopRight`, `Right`, `BottomRight`, `Bottom`, `BottomLeft`, `Left` |

<details>
<summary><code>TaskbarItemInfo</code> and <code>ThumbButtonInfo</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `ProgressState` | property | `TaskbarItemProgressState` | The look of the progress bar. The default is `None`. |
| `ProgressValue` | property | `double` | How full the bar is, from `0` to `1`. The default is `0`. |
| `Overlay` | property | `ImageSource` | A small picture over the taskbar icon. The default is `null`. |
| `Description` | property | `string` | The hint text of the taskbar item or button. The default is empty. |
| `ThumbButtonInfos` | property | `ThumbButtonInfoCollection` | The buttons on the preview. The default is `null`. |
| `ThumbnailClipMargin` | property | `Thickness` | The part of the window the preview shows. The default is all zeros. |
| `Command`, `CommandParameter`, `CommandTarget` | property | `ICommand`, `object`, `IInputElement` | The command of a button, its value and its target. The default of each is `null`. |
| `ImageSource` | property | `ImageSource` | The picture on a button. The default is `null`. |
| `IsEnabled`, `IsInteractive`, `IsBackgroundVisible` | property | `bool` | Whether a button works, reacts to the pointer and draws its background. The default of each is `true`. |
| `DismissWhenClicked` | property | `bool` | Closes the preview after a click. The default is `false`. |
| `Visibility` | property | `Visibility` | Shows or hides a button. The default is `Visible`. |

</details>

<details>
<summary><code>JumpList</code> and <code>JumpItemsRejectedEventArgs</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `AddToRecentCategory` | method | `static void (string itemPath)` | Adds a file to the recent list. Throws `ArgumentException` for an empty path or a file that does not exist. |
| `Apply` | method | `void ()` | Sends the list to the system. Throws `InvalidOperationException` between `BeginInit` and `EndInit`. |
| `BeginInit` | method | `void ()` | Starts setup. Throws `InvalidOperationException` when nested or after you changed the list. |
| `EndInit` | method | `void ()` | Ends setup. Throws `NotSupportedException` without a matching `BeginInit`. |
| `JumpItemsRejectedEventArgs` | constructor | `()`<br>`(IList<JumpItem> rejectedItems, IList<JumpItemRejectionReason> reasons)` | Throws `ArgumentException` when the two lists differ in length, or only one is `null`. |

</details>

<details>
<summary><code>WindowChrome</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `CaptionHeight` | property | `double` | The height of the area that drags the window. The default is `0`. |
| `ResizeBorderThickness`, `GlassFrameThickness` | property | `Thickness` | The resize edge and the glass frame. The default of each is all zeros. |
| `CornerRadius` | property | `CornerRadius` | How round the window corners are. The default is all zeros. |
| `NonClientFrameEdges` | property | `NonClientFrameEdges` | Which frame edges the system still draws. The default is `None`. |
| `UseAeroCaptionButtons` | property | `bool` | Lets the system handle clicks on its caption buttons. The default is `true`. |
| `GetIsHitTestVisibleInChrome`, `SetIsHitTestVisibleInChrome` | method | Attached, on an `IInputElement` | Lets an element in the caption receive clicks. Each throws `ArgumentException` for an element that is not a `DependencyObject`. |
| `GetResizeGripDirection`, `SetResizeGripDirection` | method | Attached, on an `IInputElement` | Makes an element resize the window. Each throws `ArgumentException` for an element that is not a `DependencyObject`. |

</details>

The taskbar parts differ by system:

| System | Taskbar item | Jump list |
| --- | --- | --- |
| Windows | Windows taskbar. | Windows jump list. |
| Linux | Progress only, on a launcher that shows it. | Launcher menu. |
| macOS | Progress, overlay and badge text on the dock. | Dock menu. |

> [!IMPORTANT]
> **Limit: thumbnail buttons.** `ThumbButtonInfo` buttons do not appear on Linux or macOS. Put the same actions in your window too.

See [Window](../controls/window.md#draw-your-own-title-bar) for `WindowChrome` limits.

## Microsoft.Win32

These are the file and folder dialogs. A dialog is a window that asks the user for a choice. See [file dialogs](../controls/file-dialogs.md).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `CommonDialog` | class | Is the base of the dialogs. | `ShowDialog`, `Reset`, `Tag`; all are in the block below |
| `CommonItemDialog` | class | Holds settings shared by file and folder dialogs. | `Title`, `InitialDirectory`, `DefaultDirectory`, `CustomPlaces`, `ShowHiddenItems`; all are in the block below |
| `FileDialog` | class | Is the base of the file dialogs. | `FileName`, `FileNames`, `Filter`, `DefaultExt`, `CheckFileExists`, `FileOk`; all are in the block below |
| `OpenFileDialog` | class | Lets the user pick files to open. | `Multiselect`, `OpenFile`, `OpenFiles`, `ForcePreviewPane` (Windows only), `ShowReadOnly` and `ReadOnlyChecked` (macOS checkbox) |
| `SaveFileDialog` | class | Lets the user pick a name to save to. | `OverwritePrompt`, `CreatePrompt`, `OpenFile`, `CreateTestFile` (tests that the file can be written; default `true`) |
| `OpenFolderDialog` | class | Lets the user pick folders. | `FolderName`, `FolderNames`, `SafeFolderName`, `SafeFolderNames` (names without the path), `Multiselect`, `FolderOk` |
| `FileDialogCustomPlace` | class | Adds a folder shortcut to a dialog. | `Path`, `KnownFolder` |
| `FileDialogCustomPlaces` | class | Gives ready-made shortcuts. | `Desktop`, `Documents`, `Pictures`, `Music`, `Favorites`, `Contacts`, `Cookies`, `LocalApplicationData`, `RoamingApplicationData`, `ProgramFiles`, `ProgramFilesCommon`, `Programs`, `SendTo`, `StartMenu`, `Startup`, `System`, `Templates` |

<details>
<summary><code>CommonDialog</code> members: shared by all dialogs</summary>

Showing a dialog from another thread throws `InvalidOperationException`. So does showing one in a process with no user session.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `ShowDialog` | method | `bool? ()`<br>`bool? (Window owner)` | Shows the dialog. Returns `true` when the user accepts. An owner with no window yet throws `InvalidOperationException`. On macOS the same exception applies to a missing service, an incompatible owner or a call off the main thread. On Windows, it throws `Win32Exception` if it cannot create a temporary owner window. |
| `Reset` | method | `void ()` | Puts the settings back to their defaults. |
| `Tag` | property | `object` | Any object of your own. Default `null`. |
| `CheckPermissionsToShowDialog` | method | `protected void ()` | Protected: throws `InvalidOperationException` on the wrong thread. |
| `HookProc` | method | `protected nint (nint hwnd, int msg, nint wParam, nint lParam)` | Protected: Windows message hook. It centers the dialog on its owner. |
| `RunDialog` | method | `protected bool (nint hwndOwner)` | Protected: override to show your dialog. |

</details>

<details>
<summary><code>CommonItemDialog</code> members: file and folder settings</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Title` | property | `string` | The dialog title. |
| `InitialDirectory` | property | `string` | The folder to open first. |
| `DefaultDirectory` | property | `string` | The folder used when there is no other. |
| `CustomPlaces` | property | `IList<FileDialogCustomPlace>` | Extra folder shortcuts. |
| `ShowHiddenItems` | property | `bool` | Shows hidden files. Default `false`. |
| `AddToRecent` | property | `bool` | Adds chosen items to the recent list. Default `true`. |
| `ClientGuid` | property | `Guid?` | An ID so the system remembers this dialog's state. Default `null`. |
| `DereferenceLinks` | property | `bool` | Follows shortcuts and links. Default `true`. |
| `RootDirectory` | property | `string` | The top folder of the view. Default empty. |
| `ValidateNames` | property | `bool` | Checks names before accepting. Default `true`. |
| `OnItemOk` | method | `protected void (CancelEventArgs e)` | Protected: override to reject a chosen item. |

</details>

<details>
<summary><code>FileDialog</code> members: file selection</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `FileName` | property | `string` | The first chosen file. |
| `FileNames` | property | `string[]`, get only | All chosen files, as a copy. |
| `SafeFileName`, `SafeFileNames` | property | `SafeFileName`: `string`, get only<br>`SafeFileNames`: `string[]`, get only | The names without the folder. |
| `Filter` | property | `string` | Throws `ArgumentException` for incomplete description and pattern pairs. Split pairs with `\|`. |
| `FilterIndex` | property | `int` | The chosen pair, counted from 1. Default `1`. |
| `DefaultExt` | property | `string` | The extension to add. |
| `AddExtension` | property | `bool` | Adds the extension when the user gives none. Default `true`. |
| `CheckFileExists` | property | `bool` | The file must exist. Default `false` on the base class. |
| `CheckPathExists` | property | `bool` | The folder must exist. Default `true`. |
| `RestoreDirectory` | property | `bool` | Puts the current folder back afterwards. Default `false`. Limit: only the Windows dialog uses it. |
| `FileOk` | event | `CancelEventHandler` | Raised before accepting. You can cancel. |

</details>

<details>
<summary><code>OpenFileDialog</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `ShowReadOnly`, `ReadOnlyChecked` | property | `bool` | Show the macOS read-only checkbox and get or set its state. Both default to `false`. |
| `OpenFiles` | method | `Stream[] ()` | Opens every chosen file for reading. Throws `InvalidOperationException` when a chosen name is empty. |

</details>

> [!IMPORTANT]
> **Limit on file selection.** The [macOS Open panel](../controls/file-dialogs.md#macos-details) requires existing files. Linux dialogs need GTK 3.

## System.Windows.Interop

Interop means working with native windows of the operating system. See [Windows interop](../platform/interop.md).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `WindowInteropHelper` | class | Gets the native handle of a window. | `Handle`, `Owner`, `EnsureHandle` |
| `HwndHost` | class | Puts a native child window inside your UI. | `Handle`, `UpdateWindowPos`, `MessageHook`, `WndProc` (protected: sees each window message), `DpiChanged`, `Dispose` |
| `ActiveXHost` | class | Hosts an ActiveX control, an old Windows technology. | Derived from `HwndHost`; `IsDisposed` (protected) |
| `BrowserInteropHelper` | class | Says whether the app runs inside a web browser. | `IsBrowserHosted`, `Source`, `HostScript`, `ClientSite` |
| `DynamicScriptObject` | class | Stands for a script object of a browser host. | Dynamic member access |
| `IErrorPage` | interface | Describes a custom install error page for old browser apps. | `ErrorText`, `ErrorTitle`, `ErrorFlag`, `SupportUri`, `DeploymentPath`, `LogFilePath`, `RefreshCallback`, `GetWinFxCallback` |
| `IProgressPage` | interface | Describes a custom download page for old browser apps. | `ApplicationName`, `PublisherName`, `DeploymentPath`, `UpdateProgress`, `RefreshCallback`, `StopCallback` |

A handle is a number that the operating system uses to name a window.

> [!IMPORTANT]
> **Limit: no browser hosting.** RPF apps do not run inside a browser. `IsBrowserHosted` is `false`. Every operation on a `DynamicScriptObject` fails.

`ActiveXHost` needs a Windows ActiveX provider. Without one it throws `PlatformNotSupportedException`. `IErrorPage` and `IProgressPage` exist so old code compiles.

## System.Windows.Resources

A resource stream is a file packed with your app, such as an image, that you read at run time.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `StreamResourceInfo` | class | Holds a resource stream and its file type. `Application.GetResourceStream` returns one. | `Stream`, `ContentType` |
| `ContentTypes` | class | Gives the names of content types. | `XamlContentType` |

## System.Windows.Input

These types control how the keyboard moves between elements. Focus is the state of receiving key presses. See [focus and keyboard navigation](../fundamentals/focus-and-keyboard-navigation.md).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `KeyboardNavigation` | class | Holds attached properties for Tab and arrow key behavior. | `SetTabIndex`, `SetIsTabStop`, `SetTabNavigation`, `SetControlTabNavigation`, `SetDirectionalNavigation`, `SetAcceptsReturn`, over `TabIndexProperty`, `IsTabStopProperty`, `TabNavigationProperty`, `ControlTabNavigationProperty`, `DirectionalNavigationProperty` and `AcceptsReturnProperty` |
| `KeyboardNavigationMode` | enum | Says how focus moves inside a group. | Values: `Continue`, `Once`, `Cycle`, `None`, `Contained`, `Local` |
| `CommandConverter` | class | Converts a command name in XAML into a command. | `ConvertFrom` |

## System.Windows.Media

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `TextOptions` | class | Sets how text is drawn for an element. | `SetTextRenderingMode`, `SetTextFormattingMode`, `SetTextHintingMode`, over `TextRenderingModeProperty`, `TextFormattingModeProperty` and `TextHintingModeProperty` |
| `AdornerHitTestResult` | class | Says which adorner is under a point. | `Adorner` |

Hit testing means finding what is under a point. See [text and fonts](../graphics/text-and-fonts.md) and [adorners](../controls/adorners.md).

## System.Windows.Diagnostics

These types let tools watch bindings and resource dictionaries. For everyday binding problems, see [debugging bindings](../data/debugging-bindings.md).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `BindingDiagnostics` | class | Reports failed bindings to tools. | `BindingFailed` |
| `BindingFailedEventArgs` | class | Describes one failure. | `Binding`, `Code`, `EventType`, `Message`, `Parameters` |
| `ResourceDictionaryDiagnostics` | class | Reports which resource dictionaries are loaded. | `ThemedResourceDictionaries`, `GenericResourceDictionaries`, `StaticResourceResolved`, `GetResourceDictionariesForSource`, `ThemedResourceDictionaryLoaded`, `ThemedResourceDictionaryUnloaded`, `GenericResourceDictionaryLoaded`, `GetApplicationOwners`, `GetFrameworkElementOwners`, `GetFrameworkContentElementOwners` |
| `ResourceDictionaryInfo` | class | Describes one loaded dictionary. | `Assembly`, `ResourceDictionary`, `ResourceDictionaryAssembly` (the assembly that holds the dictionary), `SourceUri` |
| `ResourceDictionaryLoadedEventArgs` | class | Holds a dictionary that loaded. | `ResourceDictionaryInfo` |
| `ResourceDictionaryUnloadedEventArgs` | class | Holds a dictionary that was removed. | `ResourceDictionaryInfo` |
| `StaticResourceResolvedEventArgs` | class | Describes a static resource lookup. | `ResourceKey`, `ResourceDictionary`, `TargetObject`, `TargetProperty` |

> [!WARNING]
> **Watch out: diagnostics are off by default.** These events work only with a debugger attached and `ENABLE_XAML_DIAGNOSTICS_SOURCE_INFO` set. Otherwise, adding a handler does nothing.

> [!IMPORTANT]
> **Limit: dictionary owners.** The `Get...Owners` methods of `ResourceDictionaryDiagnostics` always return an empty list.
