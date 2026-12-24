# System.Windows (PresentationFramework)

[Docs](../README.md) > [API reference](README.md) > System.Windows (PresentationFramework)

`System.Windows` holds the types that most apps start with: the application, windows, elements, styles, templates and resources. This page lists the ones from the `PresentationFramework` assembly. An assembly is a `.dll` file that holds compiled code. Start with [the application](../fundamentals/application.md), [windows](../fundamentals/windows.md) and [layout](../fundamentals/layout.md). For naming patterns, see [member conventions](member-conventions.md).

## Application and windows

These types start your app, open windows and end the app.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `Application` | class | Stands for your running app and owns its windows and shared resources. | `Current`, `MainWindow`, `StartupUri`, `ShutdownMode`, `Run`, `Shutdown`, `Startup`, `Exit` |
| `Window` | class | Shows a top-level area with a title bar on the screen. | `Title`, `Show`, `ShowDialog`, `Close`, `Owner`, `DialogResult`, `WindowState`, `Closing` |
| `WindowCollection` | class | Lists the open windows of the app. | `Count`, indexer `[int index]`, `GetEnumerator` |
| `ShutdownMode` | enum | Says when the app ends by itself. | Values: `OnLastWindowClose`, `OnMainWindowClose`, `OnExplicitShutdown` |
| `WindowState` | enum | Says how big a window is on the screen. | Values: `Normal`, `Minimized`, `Maximized` |
| `WindowStyle` | enum | Chooses the kind of window frame. | Values: `None`, `SingleBorderWindow`, `ThreeDBorderWindow`, `ToolWindow` |
| `WindowStartupLocation` | enum | Chooses where a window first appears. | Values: `Manual`, `CenterScreen`, `CenterOwner` |
| `ResizeMode` | enum | Says whether the user can resize or minimize a window. | Values: `NoResize`, `CanMinimize`, `CanResize`, `CanResizeWithGrip` |
| `SystemCommands` | class | Gives commands and methods for the standard window buttons. | `CloseWindow`, `MaximizeWindow`, `MinimizeWindow`, `RestoreWindow`, `ShowSystemMenu`, `CloseWindowCommand`, `MaximizeWindowCommand`, `MinimizeWindowCommand`, `RestoreWindowCommand`, `ShowSystemMenuCommand` |

<details>
<summary><code>Application</code> members: start, stop and windows</summary>

Every member needs the UI thread unless its row says otherwise. Elsewhere it throws `InvalidOperationException`. A `null` argument to a method throws `ArgumentNullException`.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Current` | property | `static Application`, get only | The application of this process, or `null`. Safe from any thread. |
| `Run` | method | `int ()`<br>`int (Window window)` | Starts the message loop and returns the exit code. Throws `InvalidOperationException` if the app already ran or is shutting down. |
| `Shutdown` | method | `void ()`<br>`void (int exitCode)` | Ends the app with an optional exit code. |
| `ShutdownMode` | property | `ShutdownMode` | When the app ends by itself. Default `OnLastWindowClose`. Throws `ArgumentOutOfRangeException` for an unknown value. |
| `MainWindow` | property | `Window` | The main window of the app. |
| `Windows` | property | `WindowCollection`, get only | The windows of the app. |
| `StartupUri` | property | `Uri` | The address of the window or page to open first. |
| `RegisterPage` | method | `void (string uri, Func<Window> factory)` | RPF addition: maps an address to a function that creates a window. |

</details>

<details>
<summary><code>Application</code> members: resources and themes</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Resources` | property | `ResourceDictionary` | Resources that every window can use. It starts empty and can be read from any thread. |
| `Properties` | property | `IDictionary`, get only | A dictionary for your own app-wide values. |
| `ThemeMode` | property | `ThemeMode` | Fluent light, dark or system colors. Experimental. Throws `ArgumentException` for an unknown value. |
| `FindResource` | method | `object (object resourceKey)` | Finds a resource in the app, the theme and the system keys. Throws `ResourceReferenceKeyNotFoundException` if none has it. |
| `TryFindResource` | method | `object (object resourceKey)` | The same search, but returns `null` when nothing is found. |

</details>

<details>
<summary><code>Application</code> members: files, cookies and compiled XAML</summary>

These members are static.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `ResourceAssembly` | property | `static Assembly` | The assembly that holds the app resources. Defaults to the entry assembly. The setter throws `InvalidOperationException` once it has a value. |
| `GetResourceStream` | method | `static StreamResourceInfo (Uri uriResource)` | Opens a resource built into the assembly. |
| `GetContentStream` | method | `static StreamResourceInfo (Uri uriContent)` | Opens a content file next to the app. Returns `null` if there is no file. |
| `GetRemoteStream` | method | `static StreamResourceInfo (Uri uriRemote)` | Opens a site-of-origin file or an HTTP address. A failed HTTP request throws `HttpRequestException`. |
| `LoadComponent` | method | `static object (Uri resourceLocator)`<br>`static void (object component, Uri resourceLocator)` | Loads compiled or loose XAML. A second argument fills an existing object. An absolute address throws `ArgumentException`. `LoadComponent` throws `InvalidOperationException` when no compiled XAML loader is registered. |
| `GetCookie` | method | `static string (Uri uri)` | Reads the cookie header for an address. It uses Windows internet settings, or a store in memory elsewhere. |
| `SetCookie` | method | `static void (Uri uri, string value)` | Stores a cookie for an address in the same place. |

</details>

<details>
<summary><code>Application</code> members: events</summary>

Handlers run on the UI thread.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Startup` | event | `StartupEventHandler` | The app is starting. |
| `Exit` | event | `ExitEventHandler` | The app is ending. |
| `Activated` | event | `EventHandler` | The app came to the front. |
| `Deactivated` | event | `EventHandler` | The app left the front. |
| `SessionEnding` | event | `SessionEndingCancelEventHandler` | The user is signing out or shutting down. You can cancel. |
| `DispatcherUnhandledException` | event | `DispatcherUnhandledExceptionEventHandler` | An error on the UI thread was not caught. |
| `Navigating` | event | `NavigatingCancelEventHandler` | A page is about to load. |
| `Navigated` | event | `NavigatedEventHandler` | Content was found and is being shown. |
| `NavigationProgress` | event | `NavigationProgressEventHandler` | Bytes arrived during a download. |
| `NavigationFailed` | event | `NavigationFailedEventHandler` | A page failed to load. |
| `NavigationStopped` | event | `NavigationStoppedEventHandler` | A load was stopped. |
| `LoadCompleted` | event | `LoadCompletedEventHandler` | A page finished loading. |
| `FragmentNavigation` | event | `FragmentNavigationEventHandler` | A jump to a named spot started. |

</details>

<details>
<summary><code>Window</code> members: show and close</summary>

Every member needs the UI thread. Elsewhere it throws `InvalidOperationException`.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Show` | method | `void ()` | Shows the window. Throws `InvalidOperationException` after the window closed, or if `ShowActivated` is `false` on a maximized window. |
| `ShowDialog` | method | `bool? ()` | Shows the window and waits until it closes. Throws `InvalidOperationException` if it is already visible. |
| `DialogResult` | property | `bool?` | The answer of a dialog. Throws `InvalidOperationException` if the window was not opened with `ShowDialog`. |
| `Hide` | method | `void ()` | Hides the window without closing it. |
| `Close` | method | `void ()` | Closes the window. |
| `Activate` | method | `bool ()` | Tries to bring the window to the front. |
| `DragMove` | method | `void ()` | Starts a move by the system. It does nothing if the system cannot move windows or no button is down. |
| `Owner` | property | `Window?` | The window that owns this one. Throws `InvalidOperationException` if either window closed, and `ArgumentException` if it would make a loop. |
| `OwnedWindows` | property | `WindowCollection`, get only | The windows that this one owns. |
| `GetWindow` | method | `static Window (DependencyObject dependencyObject)` | Static: the window that holds an element. |
| `NativeHost` | property | `object?`, get only | RPF addition: the backend object that shows the window. |

</details>

<details>
<summary><code>Window</code> members: size and position</summary>

A size or position that is not set is `NaN`.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Title` | property | `string` | The text in the title bar. Default empty. |
| `Icon` | property | `ImageSource` | The window icon. Default `null`. |
| `Left`, `Top` | property | `double` | Position of the window. Default `NaN`. |
| `SetClientSize` | method | `void (Size size)` | Sets the size of the area inside the frame. Throws `ArgumentOutOfRangeException` for a value that is not finite. |
| `SizeToContent` | property | `SizeToContent` | Sizes the window to its content. Default `Manual`. |
| `WindowStartupLocation` | property | `WindowStartupLocation` | Where the window first appears. Default `Manual`. An unknown value throws `InvalidEnumArgumentException`. |
| `WindowState` | property | `WindowState` | Normal, minimized or maximized. Default `Normal`. |
| `RestoreBounds` | property | `Rect`, get only | Size and place before minimizing or maximizing. Empty before the window shows and after it closes. |
| `ResizeMode` | property | `ResizeMode` | What the user can resize. Default `CanResize`. |

</details>

<details>
<summary><code>Window</code> members: looks and taskbar</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `WindowStyle` | property | `WindowStyle` | The kind of frame. Default `SingleBorderWindow`. |
| `AllowsTransparency` | property | `bool` | The window area can be see-through. Default `false`. |
| `Topmost` | property | `bool` | Stays above other windows. Default `false`. |
| `ShowInTaskbar` | property | `bool` | Has a taskbar button. Default `true`. |
| `ShowActivated` | property | `bool` | Takes focus when shown. Default `true`. |
| `IsActive` | property | `bool`, get only | The window is in front. |
| `TaskbarItemInfo` | property | `TaskbarItemInfo` | Progress and buttons on the taskbar. Default `null`. |
| `ThemeMode` | property | `ThemeMode` | Fluent theme for this window. Experimental. Throws `ArgumentException` for an unknown value. |

</details>

<details>
<summary><code>Window</code> members: events</summary>

Handlers run on the UI thread.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `SourceInitialized` | event | `EventHandler?` | The system window exists. |
| `ContentRendered` | event | `EventHandler` | The content was drawn. |
| `Activated` | event | `EventHandler` | The window came to the front. |
| `Deactivated` | event | `EventHandler` | The window left the front. |
| `StateChanged` | event | `EventHandler` | `WindowState` changed. |
| `LocationChanged` | event | `EventHandler` | The window moved. |
| `DpiChanged` | event | `DpiChangedEventHandler` | The window moved to a screen with another scale. |
| `Closing` | event | `CancelEventHandler?` | The window is about to close. Set `Cancel` to stop it. |
| `Closed` | event | `EventHandler?` | The window closed. |

</details>

Read [Window](../controls/window.md) for how windows behave on each system.

RPF adds two members that WPF does not have. `Application.RegisterPage` maps a URI (a text address) to code that creates a window. `Window.NativeHost` returns the object that the backend uses to show the window.

### Startup, exit and session events

A session is the time between signing in to the computer and signing out. These types describe the events at the start and end of your app.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `StartupEventArgs` | class | Holds the command-line arguments given to your app. | `Args` |
| `StartupEventHandler` | delegate | Handles `Application.Startup`. | Takes the sender and a `StartupEventArgs` |
| `ExitEventArgs` | class | Holds the number your app returns when it ends. | `ApplicationExitCode` |
| `ExitEventHandler` | delegate | Handles `Application.Exit`. | Takes the sender and an `ExitEventArgs` |
| `SessionEndingCancelEventArgs` | class | Lets you ask to stop the user from signing out or shutting down. | `ReasonSessionEnding`, `Cancel` |
| `SessionEndingCancelEventHandler` | delegate | Handles `Application.SessionEnding`. | Takes the sender and a `SessionEndingCancelEventArgs` |
| `ReasonSessionEnding` | enum | Says why the session is ending. | Values: `Logoff`, `Shutdown` |

### Message boxes

A message box is a small system window with a message and buttons. See [MessageBox](../controls/message-box.md).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `MessageBox` | class | Shows a message and waits for the user to choose a button. | `Show` |
| `MessageBoxButton` | enum | Chooses which buttons appear. | Values: `OK`, `OKCancel`, `AbortRetryIgnore`, `YesNoCancel`, `YesNo`, `RetryCancel`, `CancelTryContinue` |
| `MessageBoxImage` | enum | Chooses the picture beside the message. | Values: `None`, `Hand`, `Question`, `Exclamation`, `Asterisk`, `Stop`, `Error`, `Warning`, `Information` |
| `MessageBoxResult` | enum | Says which button the user chose. | Values: `None`, `OK`, `Cancel`, `Abort`, `Retry`, `Ignore`, `Yes`, `No`, `TryAgain`, `Continue` |
| `MessageBoxOptions` | enum | Sets extra options, such as right-to-left text. | Values: `None`, `DefaultDesktopOnly`, `RightAlign`, `RtlReading`, `ServiceNotification` |

> [!IMPORTANT]
> **Limit: message boxes need a supported system.** On a system with no built-in or installed message box service, `Show` throws `PlatformNotSupportedException`.

## Elements and layout values

Most elements derive from `FrameworkElement`.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `FrameworkElement` | class | Is the base of visible elements and adds layout, data, styles and resources. | `Width`, `Height`, `Margin`, `HorizontalAlignment`, `DataContext`, `Style`, `Resources`, `Loaded`, `FindName`, `SetBinding` |
| `FrameworkContentElement` | class | Is the base of text content that has no layout of its own, such as a `Paragraph`. | `DataContext`, `Style`, `Resources`, `Parent`, `Name`, `SetBinding` |
| `IFrameworkInputElement` | interface | Marks an input element that has a name. | `Name` |
| `HorizontalAlignment` | enum | Places an element from left to right in its space. | Values: `Left`, `Center`, `Right`, `Stretch` |
| `VerticalAlignment` | enum | Places an element from top to bottom in its space. | Values: `Top`, `Center`, `Bottom`, `Stretch` |
| `Thickness` | struct | Holds a size for each of four edges, used for `Margin` and `Padding`. | `Left`, `Top`, `Right`, `Bottom`, `Deconstruct` (splits it into four numbers; RPF addition) |
| `CornerRadius` | struct | Holds the roundness of each of four corners. | `TopLeft`, `TopRight`, `BottomLeft`, `BottomRight`, `Deconstruct` (splits it into four numbers; RPF addition) |
| `GridLength` | struct | Holds the width or height of a grid row or column. | `Value`, `GridUnitType`, `IsAuto`, `IsStar`, `IsAbsolute` (a fixed size), `Auto` |
| `GridUnitType` | enum | Says how to read a `GridLength`. | Values: `Auto`, `Pixel`, `Star` |
| `PropertyPath` | class | Names a property to follow, used by bindings and animations. | `Path`, `PathParameters` |

<details>
<summary><code>FrameworkElement</code> members: size and layout</summary>

Sizes are in device-independent units.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Width`, `Height` | property | `double` | The wanted size. Default `NaN`, which means "size to content". |
| `MinWidth`, `MinHeight` | property | `double` | The smallest size. Default `0`. |
| `MaxWidth`, `MaxHeight` | property | `double` | The largest size. Default infinity. |
| `ActualWidth`, `ActualHeight` | property | `double`, get only | The size after layout. |
| `Margin` | property | `Thickness` | Space outside the element. Default `0`. |
| `HorizontalAlignment` | property | `HorizontalAlignment` | Placement from left to right. Default `Stretch`. |
| `VerticalAlignment` | property | `VerticalAlignment` | Placement from top to bottom. Default `Stretch`. |
| `LayoutTransform` | property | `Transform` | A transform applied before layout. Default identity. |
| `UseLayoutRounding` | property | `bool` | Snaps layout to whole pixels, for this element and its children. Default `false`. |
| `FlowDirection` | property | `FlowDirection` | Text and layout direction. Default `LeftToRight`, inherited. |
| `GetFlowDirection`, `SetFlowDirection` | method | `GetFlowDirection`: `static FlowDirection (DependencyObject element)`<br>`SetFlowDirection`: `static void (DependencyObject element, FlowDirection value)` | Read or set the direction on any object. A `null` object throws `ArgumentNullException`. |
| `MeasureOverride` | method | `protected Size (Size availableSize)` | Override to say how much space your element wants. |
| `ArrangeOverride` | method | `protected Size (Size finalSize)` | Override to place the content. |
| `ParentLayoutInvalidated` | method | `protected void (UIElement child)` | Override to react when a child asks its parent to lay out again. Does nothing by default. |
| `UpdateLayout` | method | `void ()` | Runs pending layout now. |
| `BringIntoView` | method | `void ()`<br>`void (Rect targetRectangle)` | Asks scrolling parents to show the element, or a part of it. |
| `RequestBringIntoView` | event | `RequestBringIntoViewEventHandler` | Raised by that request. |
| `SizeChanged` | event | `SizeChangedEventHandler` | The size changed after layout. |

</details>

<details>
<summary><code>FrameworkElement</code> members: data, bindings and resources</summary>

These members need the UI thread, else `InvalidOperationException`. A `null` argument throws `ArgumentNullException`.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `DataContext` | property | `object` | The default source for bindings. Default `null`, inherited. |
| `DataContextChanged` | event | `DependencyPropertyChangedEventHandler` | `DataContext` changed. |
| `BindingGroup` | property | `BindingGroup` | A group that edits several bindings together. Default `null`, inherited. |
| `SetBinding` | method | `BindingExpressionBase (DependencyProperty dp, BindingBase binding)`<br>`BindingExpression (DependencyProperty dp, string path)`<br>`BindingExpression (string property, Binding binding)`<br>`BindingExpressionBase (string property, BindingBase binding)` | Binds a property. A read-only or unbindable property throws `ArgumentException`. The string forms throw `NotSupportedException` for a name that is not a dependency property. |
| `GetBindingExpression` | method | `BindingExpression (DependencyProperty dp)` | The live binding on a property, or `null`. `GetBindingExpression` throws `InvalidOperationException` from another thread. |
| `ClearBinding` | method | `void (DependencyProperty property)` | Removes a binding from a property. `ClearBinding` throws `InvalidOperationException` from another thread. |
| `SetTemplateBinding` | method | `BindingExpression (DependencyProperty property, Binding binding)`<br>`BindingExpressionBase (DependencyProperty property, BindingBase binding)`<br>`BindingExpression (string property, Binding binding)`<br>`BindingExpressionBase (string property, BindingBase binding)`<br>`BindingExpression (DependencyProperty property, Binding binding, bool templateBinding)`<br>`BindingExpression (string property, Binding binding, bool templateBinding)` | RPF addition: binds at template level, so a local value wins. `SetTemplateBinding` throws `ArgumentException` for a read-only property or an empty name, `InvalidOperationException` for an unknown name, and `NotSupportedException` when a composite binding names a plain property. |
| `SourceUpdated` | event | `EventHandler<DataTransferEventArgs>` | A binding with `NotifyOnSourceUpdated` wrote to its source. |
| `TargetUpdated` | event | `EventHandler<DataTransferEventArgs>` | A binding with `NotifyOnTargetUpdated` wrote to the target. |
| `Resources` | property | `ResourceDictionary` | The resources of this element. |
| `FindResource` | method | `object (object resourceKey)` | Finds a resource up the tree. Throws `ResourceReferenceKeyNotFoundException` if not found. |
| `TryFindResource` | method | `object (object resourceKey)` | The same search, but does not throw when not found. |
| `SetResourceReference` | method | `void (DependencyProperty dependencyProperty, object resourceKey)` | Points a property at a resource key and follows changes. |
| `SetTemplateResourceReference` | method | `void (DependencyProperty dependencyProperty, object resourceKey)` | RPF addition: the same at template level. `SetTemplateResourceReference` throws `InvalidOperationException` when style triggers keep changing each other. |

</details>

<details>
<summary><code>FrameworkElement</code> members: styles and templates</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Style` | property | `Style` | The style set on this element. Default `null`. |
| `DefaultStyleKey` | property | `protected object` | Protected: the key of the theme style. Default `null`. |
| `UpdateDefaultStyle` | method | `void ()` | Picks the style again. `UpdateDefaultStyle` throws `InvalidOperationException` when style triggers keep changing each other. |
| `OverridesDefaultStyle` | property | `bool` | Ignores the theme style. Default `false`. |
| `FocusVisualStyle` | property | `Style` | The style of the keyboard focus outline. |
| `ApplyTemplate` | method | `bool ()` | Builds the template now. Returns whether it built anything. |
| `OnApplyTemplate` | method | `void ()` | Override to find template parts. |
| `GetTemplateChild` | method | `protected DependencyObject (string childName)` | Protected: finds a named part of the template. |
| `TemplatedParent` | property | `DependencyObject`, get only | The control whose template made this element, or `null`. |
| `Triggers` | property | `TriggerCollection`, get only | Event triggers set on this element. |
| `InheritanceBehavior` | property | `protected InheritanceBehavior` | Protected: stops property and resource lookup at this element. Throws `InvalidOperationException` after initialization. `InheritanceBehavior` throws `InvalidEnumArgumentException` for an unknown value. |
| `BeginStoryboard` | method | `void (Storyboard storyboard)`<br>`void (Storyboard storyboard, HandoffBehavior handoffBehavior)`<br>`void (Storyboard storyboard, HandoffBehavior handoffBehavior, bool isControllable)` | Starts a storyboard here. A `null` storyboard throws `ArgumentNullException`. |

</details>

<details>
<summary><code>FrameworkElement</code> members: tree, names and lifetime</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Name` | property | `string` | The name of the element. Default empty. |
| `Parent` | property | `DependencyObject`, get only | The logical parent, or `null`. |
| `LogicalChildren` | property | `protected IEnumerator`, get only | Protected: override to list logical children. |
| `AddLogicalChild`, `RemoveLogicalChild` | method | `protected void (object child)` | Protected: set or clear this element as a child's logical parent. |
| `AddChildVisual`, `RemoveChildVisual` | method | `protected void (Visual child)` | Protected: add or remove a visual child and its parent link. |
| `FindName` | method | `object (string name)` | Finds a named object in this name scope. |
| `RegisterName`, `UnregisterName` | method | `RegisterName`: `void (string name, object scopedElement)`<br>`UnregisterName`: `void (string name)` | Add or remove a name. Throws `InvalidOperationException` if no name scope exists. |
| `BeginInit`, `EndInit` | method | `void ()` | Group setup of properties. Throws `InvalidOperationException` if the calls do not pair. |
| `IsInitialized` | property | `bool`, get only | Setup is finished. |
| `Initialized` | event | `EventHandler` | Raised once when setup finishes. |
| `IsLoaded` | property | `bool`, get only | The element is in a shown tree. |
| `Loaded` | event | `RoutedEventHandler` | The element was laid out and is ready. |
| `Unloaded` | event | `RoutedEventHandler` | The element left the tree. |

</details>

<details>
<summary><code>FrameworkElement</code> members: input, tooltips and extras</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Cursor` | property | `Cursor` | The mouse pointer over the element. Default `null`. The `Cursor` constructor throws `ArgumentException` for data that is not a cursor. |
| `ForceCursor` | property | `bool` | Makes children use this pointer too. Default `false`. |
| `InputScope` | property | `InputScope` | What kind of text is expected, for input methods. Default `null`, inherited. |
| `Language` | property | `XmlLanguage` | The language of the content. Default `en-US`. |
| `Tag` | property | `object` | Any object of your own. |
| `ToolTip` | property | `object` | The hint shown on hover. |
| `ToolTipOpening`, `ToolTipClosing` | event | `ToolTipEventHandler` | A tooltip is about to show or hide. |
| `ContextMenu` | property | `ContextMenu` | The right-click menu. Default `null`. |
| `ContextMenuOpening`, `ContextMenuClosing` | event | `ContextMenuEventHandler` | The menu is about to open, or closed. |

</details>

<details>
<summary><code>FrameworkContentElement</code> members: data, resources and styles</summary>

Every `null` argument throws `ArgumentNullException`. Members that change the element need the UI thread, else `InvalidOperationException`.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `DataContext` | property | `object` | The default source for bindings. Default `null`, inherited. |
| `DataContextChanged` | event | `DependencyPropertyChangedEventHandler` | `DataContext` changed. |
| `BindingGroup` | property | `BindingGroup` | A group that edits bindings together. Default `null`. |
| `SetBinding` | method | `BindingExpressionBase (DependencyProperty dp, BindingBase binding)`<br>`BindingExpression (DependencyProperty dp, string path)` | Binds a property. A read-only property throws `ArgumentException`. |
| `GetBindingExpression` | method | `BindingExpression (DependencyProperty dp)` | The live binding on a property, or `null`. `GetBindingExpression` throws `InvalidOperationException` from another thread. |
| `SourceUpdated`, `TargetUpdated` | event | `EventHandler<DataTransferEventArgs>` | A binding with the matching notify switch moved a value. |
| `Resources` | property | `ResourceDictionary` | Resources of this content. |
| `FindResource` | method | `object (object resourceKey)` | Finds a resource up the tree. Throws `ResourceReferenceKeyNotFoundException` if not found. |
| `TryFindResource` | method | `object (object resourceKey)` | The same search, but does not throw when not found. |
| `SetResourceReference` | method | `void (DependencyProperty dp, object name)` | Points a property at a resource key. |
| `Style` | property | `Style?` | The style in use. Default `null`. Setting `Style` throws `InvalidOperationException` when style triggers keep changing each other. |
| `DefaultStyleKey` | property | `protected object` | Protected: the key of the theme style. |
| `UpdateDefaultStyle` | method | `void ()` | Picks the style again. `UpdateDefaultStyle` throws `InvalidOperationException` when style triggers keep changing each other. |
| `OverridesDefaultStyle` | property | `bool` | Ignores the theme style. Default `false`. |
| `FocusVisualStyle` | property | `Style?` | Style of the focus outline. |
| `BeginStoryboard` | method | `void (Storyboard storyboard)`<br>`void (Storyboard storyboard, HandoffBehavior handoffBehavior)`<br>`void (Storyboard storyboard, HandoffBehavior handoffBehavior, bool isControllable)` | Starts a storyboard here. |

</details>

<details>
<summary><code>FrameworkContentElement</code> members: tree, names and lifetime</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Name` | property | `string` | The name of the content. Default empty. |
| `Parent` | property | `DependencyObject?`, get only | The element that owns this one, or `null`. |
| `TemplatedParent` | property | `DependencyObject`, get only | Limit: always `null` for content elements. |
| `LogicalChildren` | property | `protected IEnumerator`, get only | Protected: override to list children. |
| `AddLogicalChild`, `RemoveLogicalChild` | method | `protected void (object child)` | Protected: set or clear the parent link. Adding a child that has a parent throws `InvalidOperationException`. |
| `FindName` | method | `object (string name)` | Finds a named object in the nearest name scope. |
| `RegisterName`, `UnregisterName` | method | `RegisterName`: `void (string name, object scopedElement)`<br>`UnregisterName`: `void (string name)` | Add or remove a name. Throws `InvalidOperationException` if no name scope exists. |
| `BeginInit`, `EndInit` | method | `void ()` | Group setup of properties. Unpaired calls throw `InvalidOperationException`. |
| `IsInitialized` | property | `bool`, get only | Setup is finished. |
| `Initialized` | event | `EventHandler` | Raised when setup finishes. |
| `IsLoaded` | property | `bool`, get only | A parent element is loaded. |
| `Loaded`, `Unloaded` | event | `RoutedEventHandler` | The content entered or left a shown tree. |
| `BringIntoView` | method | `void ()` | Asks scrolling parents to show it. |

</details>

<details>
<summary><code>FrameworkContentElement</code> members: input, tooltips and extras</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Cursor` | property | `Cursor` | The mouse pointer over the content. Default `null`. |
| `ForceCursor` | property | `bool` | Makes children use it too. Default `false`. |
| `InputScope` | property | `InputScope` | The kind of text expected. Default `null`. |
| `Language` | property | `XmlLanguage` | The language. Default `en-US`. |
| `Tag` | property | `object?` | Any object of your own. Default `null`. |
| `ToolTip` | property | `object?` | The hint shown on hover. Default `null`. |
| `ToolTipOpening`, `ToolTipClosing` | event | `ToolTipEventHandler` | A tooltip is about to show or hide. |
| `ContextMenu` | property | `ContextMenu` | The right-click menu. Default `null`. |
| `ContextMenuOpening`, `ContextMenuClosing` | event | `ContextMenuEventHandler` | The menu is about to open, or closed. |

</details>

The [Grid](../controls/grid.md) page explains `GridLength`. [Layout](../fundamentals/layout.md) explains margins and alignment.

<details>
<summary><code>PropertyPath</code> and <code>MessageBox</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `PropertyPath` | constructor | `PropertyPath(string path, params object[] pathParameters)` | `PropertyPath` throws `InvalidOperationException` for bad path syntax or a bad parameter. |
| `Path` | property | `string` | The path text. Setting `Path` to bad syntax throws `InvalidOperationException`. |
| `Show` | method | `MessageBoxResult Show(...)` | `MessageBox.Show` throws `ArgumentException` when you give an owner window with the `DefaultDesktopOnly` or `ServiceNotification` option. `Show` throws `InvalidEnumArgumentException` for a button, icon or default result that is not a listed value. |

</details>

`Grid.ShowGridLines` draws lines between cells to help you design. The default is `false`.

### Trees, properties and element events

The logical tree is the tree of elements as you wrote them. See [element trees](../fundamentals/trees.md) and [dependency properties](../fundamentals/dependency-properties.md).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `LogicalTreeHelper` | class | Walks the logical tree. | `GetParent`, `GetChildren`, `FindLogicalNode`, `BringIntoView` |
| `FrameworkPropertyMetadata` | class | Describes how a dependency property affects layout and bindings. | `AffectsMeasure`, `AffectsRender`, `Inherits`, `BindsTwoWayByDefault`, `Journal`; all are in the block below |
| `FrameworkPropertyMetadataOptions` | enum | Combines the same choices as flags for a property you register. | Values: `None`, `AffectsMeasure`, `AffectsArrange`, `AffectsParentMeasure`, `AffectsParentArrange`, `AffectsRender`, `Inherits`, `OverridesInheritanceBehavior`, `NotDataBindable`, `BindsTwoWayByDefault`, `Journal`, `SubPropertiesDoNotAffectRender` |
| `DependencyPropertyHelper` | class | Says where a property value came from. | `GetValueSource`, `IsTemplatedValueDynamic` |
| `ValueSource` | struct | Holds the answer from `GetValueSource`. | `BaseValueSource`, `IsAnimated`, `IsCoerced`, `IsCurrent`, `IsExpression` |
| `BaseValueSource` | enum | Names the origin of a value, such as a style or a local set. | Values: `Unknown`, `Default`, `Inherited`, `DefaultStyle`, `DefaultStyleTrigger`, `Style`, `TemplateTrigger`, `StyleTrigger`, `ImplicitStyleReference`, `ParentTemplate`, `ParentTemplateTrigger`, `Local` |
| `InheritanceBehavior` | enum | Controls how property and resource lookup continues up the tree. | Values: `Default`, `SkipToAppNow`, `SkipToAppNext`, `SkipToThemeNow`, `SkipToThemeNext`, `SkipAllNow`, `SkipAllNext` |
| `AttachedPropertyBrowsableForChildrenAttribute` | class | Tells design tools to offer an attached property on child elements. | `IncludeDescendants` |
| `Localization` | class | Holds attached text notes that translation tools use. | `GetAttributes`, `SetAttributes`, `GetComments`, `SetComments`, over `AttributesProperty` and `CommentsProperty` |
| `LostFocusEventManager` | class | Listens for focus loss without keeping the listener in memory. | `AddHandler`, `RemoveHandler`, `AddListener`, `RemoveListener` (for an `IWeakEventListener`) |

<details>
<summary><code>FrameworkPropertyMetadata</code> members</summary>

All switches default to `false`. After the property is registered, setting `AffectsMeasure`, `AffectsArrange`, `AffectsParentMeasure`, `AffectsParentArrange`, `AffectsRender`, `Inherits`, `OverridesInheritanceBehavior`, `BindsTwoWayByDefault`, `DefaultUpdateSourceTrigger`, `IsNotDataBindable`, `Journal` or `SubPropertiesDoNotAffectRender` throws `InvalidOperationException`.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `AffectsMeasure` | property | `bool` | A change asks for a new size. |
| `AffectsArrange` | property | `bool` | A change asks for a new arrangement. |
| `AffectsParentMeasure` | property | `bool` | A change asks the parent for a new size. |
| `AffectsParentArrange` | property | `bool` | A change asks the parent to arrange again. |
| `AffectsRender` | property | `bool` | A change redraws the element. |
| `Inherits` | property | `bool` | Children take the value. |
| `OverridesInheritanceBehavior` | property | `bool` | The inherited value passes an `InheritanceBehavior` stop. |
| `BindsTwoWayByDefault` | property | `bool` | Bindings write back unless told otherwise. |
| `DefaultUpdateSourceTrigger` | property | `UpdateSourceTrigger` | When bindings write back. `Default` throws `ArgumentException`. |
| `IsNotDataBindable` | property | `bool` | Bindings are refused. |
| `IsDataBindingAllowed` | property | `bool`, get only | The property is writable and bindable. |
| `Journal` | property | `bool` | Page history saves the value. |
| `SubPropertiesDoNotAffectRender` | property | `bool` | A change inside the value, such as a brush color, does not redraw. |

</details>

The next rows are event data and delegates. A delegate is a method type that an event handler must match.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `SizeChangedEventArgs` | class | Holds the old and new size of an element. | `PreviousSize`, `NewSize`, `WidthChanged`, `HeightChanged` |
| `SizeChangedEventHandler` | delegate | Handles `SizeChanged`. | Takes the sender and a `SizeChangedEventArgs` |
| `RoutedPropertyChangedEventArgs<T>` | class | Holds the old and new value of a changed property. | `OldValue`, `NewValue` |
| `RoutedPropertyChangedEventHandler<T>` | delegate | Handles a routed property change. | Takes the sender and a `RoutedPropertyChangedEventArgs<T>` |
| `ExceptionRoutedEventArgs` | class | Holds an error reported by an event. | `ErrorException` |
| `RequestBringIntoViewEventArgs` | class | Asks a parent to scroll an element into view. | `TargetObject`, `TargetRect` |
| `RequestBringIntoViewEventHandler` | delegate | Handles that request. | Takes the sender and a `RequestBringIntoViewEventArgs` |
| `MediaScriptCommandRoutedEventArgs` | class | Holds a command that was stored inside a media file. | `ParameterType`, `ParameterValue` |

## Styles and triggers

See [styles and triggers](../fundamentals/styles-and-triggers.md).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `Style` | class | Groups setters and triggers for a type of element. | `TargetType`, `BasedOn`, `Setters`, `Triggers`, `Resources`, `Seal` (locks the style), `UnregisterName` |
| `SetterBase` | class | Is the base of the setter types. | `IsSealed`, `CheckSealed` (a protected method that throws `InvalidOperationException` once sealed) |
| `SetterBaseCollection` | class | Holds the setters of a style or trigger. | `Add`, `IsSealed` |
| `Setter` | class | Sets one property to one value. | `Property`, `Value`, `TargetName`, and the XAML hooks `ReceiveMarkupExtension` and `ReceiveTypeConverter` |
| `EventSetter` | class | Attaches an event handler from a style. | `Event`, `Handler`, `HandledEventsToo` |
| `TriggerBase` | class | Is the base of the trigger types. | `EnterActions`, `ExitActions`, `Setters` |
| `TriggerCollection` | class | Holds the triggers of a style or template. | `Add`, `IsSealed` |
| `Trigger` | class | Applies setters while a property has a value. | `Property`, `Value`, `Setters`, `SourceName`, and the XAML hook `ReceiveTypeConverter` |
| `DataTrigger` | class | Applies setters while a bound value matches. | `Binding`, `Value`, `Setters`, and the XAML hook `ReceiveMarkupExtension` |
| `MultiTrigger` | class | Applies setters while several properties all match. | `Conditions`, `Setters` |
| `MultiDataTrigger` | class | Applies setters while several bound values all match. | `Conditions`, `Setters` |
| `Condition` | class | Describes one test inside a multi trigger. | `Property`, `Binding`, `Value`, `SourceName`, and the XAML hooks `ReceiveMarkupExtension` and `ReceiveTypeConverter` |
| `ConditionCollection` | class | Holds the conditions of a multi trigger. | `Add`, `IsSealed` |
| `EventTrigger` | class | Runs actions when a routed event is raised. | `RoutedEvent`, `Actions`, `SourceName`, and the protected `AddChild` and `AddText` that XAML uses (text other than spaces is refused) |
| `TriggerAction` | class | Is the base of the actions a trigger runs, such as starting an animation. | Derive from it |
| `TriggerActionCollection` | class | Holds the actions of a trigger. | `Add`, `Insert`, `Remove`, indexer `[int index]` |
| `StyleTypedPropertyAttribute` | class | Tells tools which element type a style property is meant for. | `Property`, `StyleTargetType` |

A style freezes each [freezable](../fundamentals/dependency-properties.md) value, such as a brush, when it is first used.

<details>
<summary>Style, setter, trigger and condition members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Style.TargetType` | property | `Type` | The element type. Setting `TargetType` on a style in use throws `InvalidOperationException`. |
| `Style.Resources` | property | `ResourceDictionary` | Resources of the style. Setting `Resources` on a style in use throws `InvalidOperationException`. |
| `Setter` | constructor | `Setter(DependencyProperty property, object value)` | `Setter` throws `ArgumentException` for `DependencyProperty.UnsetValue`. |
| `Setter.Property` | property | `DependencyProperty` | The property to set. Setting `Property` to the `Name` property throws `InvalidOperationException`. Setting `Property` to a read-only property throws `ArgumentException`. |
| `Condition.Binding` | property | `BindingBase` | The value to watch. Setting `Binding` throws `InvalidOperationException` after use, or when `Property` is set. |
| `Condition.SourceName` | property | `string` | The named element to watch. Setting `SourceName` after use throws `InvalidOperationException`. |
| `DataTrigger.Binding` | property | `BindingBase` | The value to watch. Setting `Binding` after use throws `InvalidOperationException`. |
| `DataTrigger.Value` | property | `object` | The value to match. Setting `Value` after use throws `InvalidOperationException`. A markup extension or expression throws `ArgumentException`. |
| `Add`, `Insert` | method | `void Add(TriggerAction item)`<br>`void Insert(int index, TriggerAction item)` | Members of `TriggerActionCollection`. Through `IList`, `Add` and `Insert` throw `ArgumentException` for a value that is not a `TriggerAction`. |

</details>

> [!WARNING]
> **Watch out: values in setters.** A setter value that is a freezable and cannot be frozen throws `NotSupportedException`. Use a value that can be frozen.

## Visual states and template parts

A visual state is a named look, such as "pressed". `VisualStateManager` moves a control between looks.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `VisualStateManager` | class | Changes a control to a named state. | `GoToState`, `GoToElementState`, `GetVisualStateGroups` (`VisualStateGroupsProperty`), `GetCustomVisualStateManager` (`CustomVisualStateManagerProperty`), `RaiseCurrentStateChanging` and `RaiseCurrentStateChanged` (for a custom manager) |
| `VisualStateGroup` | class | Holds states where only one can be active. | `Name`, `States`, `Transitions`, `CurrentState`, `CurrentStateChanging` (before a change), `CurrentStateChanged` (after it) |
| `VisualState` | class | Names one look and the animation that shows it. | `Name`, `Storyboard` |
| `VisualTransition` | class | Describes how to move from one state to another. | `From`, `To`, `Storyboard`, `GeneratedDuration`, `GeneratedEasingFunction` |
| `VisualStateChangedEventArgs` | class | Holds the old and new state. | `OldState`, `NewState`, `Control`, `StateGroupsRoot` (the element that holds the groups) |
| `TemplatePartAttribute` | class | Documents an element that a template should name. | `Name`, `Type` |
| `TemplateVisualStateAttribute` | class | Documents a state that a control uses. | `Name`, `GroupName` |

<details>
<summary><code>VisualStateManager</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `GoToState`, `GoToElementState` | method | `static bool GoToState(FrameworkElement control, string stateName, bool useTransitions)`<br>`static bool GoToElementState(FrameworkElement stateGroupsRoot, string stateName, bool useTransitions)` | Change state. `GoToState` and `GoToElementState` pass on an `InvalidOperationException` when a custom manager gives the base method a state without its group. |
| `GoToStateCore` | protected method | `bool GoToStateCore(FrameworkElement control, FrameworkElement stateGroupsRoot, string stateName, VisualStateGroup group, VisualState state, bool useTransitions)` | Override to control state changes. The base `GoToStateCore` throws `InvalidOperationException` for a state without its group. |

</details>

## Templates

See [control templates](../fundamentals/templates.md) and [data templates](../data/data-templates.md).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `FrameworkTemplate` | class | Is the base of the template types. | `VisualTree`, `Resources`, `LoadContent`, `HasContent`, `IsSealed`; all are in the block below |
| `DataTemplate` | class | Describes how to show a piece of data. The `DataTemplate` constructor throws `ArgumentException` for a data type that is not a `Type` or a `string`. | `DataType`, `Triggers`, `DataTemplateKey`, `Factory` (RPF addition: a function that builds the element for a data object) |
| `HierarchicalDataTemplate` | class | Describes data that has child items, such as a tree. | `ItemsSource`, `ItemTemplate`, `ItemTemplateSelector`, `ItemContainerStyle`, `ItemContainerStyleSelector`, `ItemStringFormat`, `ItemBindingGroup`, `AlternationCount` (all for the child level) |
| `TemplateKey` | class | Is the base of keys that find a template by data type. | `DataType` |
| `DataTemplateKey` | class | Finds a `DataTemplate` for a data type. | `DataType` |
| `FrameworkElementFactory` | class | Builds a template in code. | `AppendChild`, `SetValue`, `SetBinding`, `SetResourceReference`, `Name`, `FirstChild`, `NextSibling` |
| `TemplateBindingExtension` | class | Links a template property to a property of the templated control. | `Property`, `Converter`, `ConverterParameter` |
| `TemplateContent` | class | Holds template content until a control needs it. | Used by the XAML reader |
| `TemplateContentLoader` | class | Reads template content from XAML for later use. | Used by the XAML reader |

<details>
<summary><code>FrameworkElementFactory</code> and <code>TemplateKey</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Type` | property | `Type` | What to build. Setting `Type` throws `InvalidOperationException` after sealing or when the factory holds text. |
| `Name` | property | `string` | The name of the built element. An empty `Name` throws `ArgumentException`. |
| `AppendChild` | method | `void AppendChild(FrameworkElementFactory child)` | `AppendChild` throws `ArgumentException` for a child that has a parent, and `InvalidOperationException` after sealing or when the factory holds text. |
| `SetValue` | method | `void SetValue(DependencyProperty dp, object value)` | `SetValue` throws `ArgumentException` for an invalid value or read-only property, and `InvalidOperationException` after sealing. |
| `SetBinding` | method | `void SetBinding(DependencyProperty dp, BindingBase binding)` | `SetBinding` throws `InvalidOperationException` after sealing. |
| `SetResourceReference` | method | `void SetResourceReference(DependencyProperty dp, object name)` | `SetResourceReference` throws `InvalidOperationException` after sealing. |
| `AddHandler`, `RemoveHandler` | method | `void AddHandler(RoutedEvent routedEvent, Delegate handler)`<br>`void RemoveHandler(RoutedEvent routedEvent, Delegate handler)` | `AddHandler` and `RemoveHandler` throw `ArgumentException` for the wrong delegate type, and `InvalidOperationException` after sealing. |
| `TemplateKey` | constructor | `TemplateKey(TemplateType templateType, object dataType)` (protected) | `TemplateKey` throws `ArgumentException` unless the data type is a `Type` or string other than `object`. |
| `DataType` | property | `object` | The data type of a template key. `DataType` throws `ArgumentException` for a bad type, and `InvalidOperationException` outside initialization or on a second change. |

</details>

<details>
<summary><code>FrameworkTemplate</code> members</summary>

Members need the UI thread until the template is sealed. On a sealed template, changing `VisualTree`, `Template` or `Resources` throws `InvalidOperationException`.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `VisualTree` | property | `FrameworkElementFactory` | The factory tree. A content element type throws `ArgumentException`. |
| `Template` | property | `TemplateContent` | The stored XAML content. Setting it twice throws `XamlParseException`. `null` throws `NullReferenceException`. |
| `HasContent` | property | `bool`, get only | XAML content was set. |
| `Resources` | property | `ResourceDictionary` | Resources for the built elements. |
| `LoadContent` | method | `DependencyObject ()` | Builds a new, separate tree. |
| `Seal` | method | `void ()` | Locks the template. |
| `IsSealed` | property | `bool`, get only | The template is locked. |
| `FindName` | method | `object (string name, FrameworkElement templatedParent)` | Finds a named part on an element. Throws `InvalidOperationException` if the element does not use this template. |
| `RegisterName`, `UnregisterName` | method | `RegisterName`: `void (string name, object scopedElement)`<br>`UnregisterName`: `void (string name)` | Add or remove a name of the template itself. |
| `ValidateTemplatedParent` | method | `protected void (FrameworkElement templatedParent)` | Protected: override to reject an element. Does nothing by default. |

</details>

`FrameworkElementFactory` is an older way to build templates. Write templates in XAML where you can.

> [!IMPORTANT]
> **Limit: factory values.** `FrameworkElementFactory.SetValue` throws `NotSupportedException` for an element or visual value, except as a tooltip.

## Resources

A resource dictionary holds resources by key. See [resources](../fundamentals/resources.md).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `ResourceDictionary` | class | Stores resources by key and can merge other dictionaries. | `Source`, `MergedDictionaries`, `Add`, `Contains`, `TryGetValue`, `RegisterSource`; all are in the block below |
| `ResourceKey` | class | Is the base of keys that live in an assembly. | `Assembly` |
| `ComponentResourceKey` | class | Makes a key that other projects can use to find your resource. | `TypeInTargetAssembly`, `ResourceId` |
| `StaticResourceExtension` | class | Looks up a resource once, when the XAML loads. | `ResourceKey` |
| `DynamicResourceExtension` | class | Looks up a resource and follows later changes. | `ResourceKey` |
| `ThemeDictionaryExtension` | class | Points a dictionary at the theme files of an assembly. | `AssemblyName` |
| `ThemeInfoAttribute` | class | Tells RPF where an assembly keeps its theme dictionaries. | `GenericDictionaryLocation`, `ThemeDictionaryLocation` |
| `ResourceDictionaryLocation` | enum | Says where theme dictionaries are. | Values: `None`, `SourceAssembly`, `ExternalAssembly` |
| `ResourceReferenceKeyNotFoundException` | class | Reports a resource key that was not found. | `Key` |
| `DeferrableContent` | class | Holds resource content that is read later. | Used by the XAML reader |
| `ColorConvertedBitmapExtension` | class | Lets XAML describe an image converted between color profiles. | Constructor |

<details>
<summary>Resource key and extension members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `TypeInTargetAssembly` | property | `Type` | The type that names the assembly. Setting `TypeInTargetAssembly` twice throws `InvalidOperationException`. |
| `ResourceId` | property | `object` | The key within the assembly. Setting `ResourceId` twice throws `InvalidOperationException`. |
| `ColorConvertedBitmapExtension` | constructor | `ColorConvertedBitmapExtension(object image)` | `ColorConvertedBitmapExtension` throws `InvalidOperationException` for more than three parts in the text. |

</details>

<details>
<summary><code>ResourceDictionary</code> members: entries</summary>

Writing to a read-only dictionary throws `InvalidOperationException`. A `null` key throws `ArgumentNullException`.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `this` | indexer | `object this[object key]` | The resource for a key, from this or a merged dictionary. |
| `Add` | method | `void (object key, object value)` | Adds an entry. |
| `Remove` | method | `void (object key)` | Removes a local entry. `Remove` throws `InvalidOperationException` on a read-only dictionary, or when merged dictionaries form a loop. |
| `Clear` | method | `void ()` | Removes all local entries. `Clear` throws `InvalidOperationException` on a read-only dictionary. |
| `Contains`, `ContainsKey` | method | `bool (object key)` | Says whether a key resolves. `Contains` and `ContainsKey` throw `InvalidOperationException` when merged dictionaries form a loop. |
| `TryGetValue` | method | `bool (object key, out object value)` | Gets a resource if it exists. `TryGetValue` throws `InvalidOperationException` when merged dictionaries form a loop. |
| `Count` | property | `int`, get only | The number of local entries. |
| `Keys`, `Values` | property | `ICollection`, get only | Copies of the local keys and values. |
| `CopyTo` | method | `void (DictionaryEntry[] array, int arrayIndex)` | Copies local entries. `CopyTo` throws `ArgumentOutOfRangeException` for a bad index, and `ArgumentException` for a small or unsuitable array. |
| `GetEnumerator` | method | `IDictionaryEnumerator ()` | Walks the local entries. |
| `IsReadOnly` | property | `bool`, get only | Entries cannot change. |
| `IsFixedSize` | property | `bool`, get only | Always `false`. |

</details>

<details>
<summary><code>ResourceDictionary</code> members: merging and loading</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `MergedDictionaries` | property | `Collection<ResourceDictionary>`, get only | Dictionaries added in. The last one wins. |
| `Source` | property | `Uri?` | Loads the dictionary from an address. An unsupported address throws `ArgumentException` or `NotSupportedException`. A missing application resource makes `Source` throw `IOException`. A loop of sources makes `Source` throw `InvalidOperationException`. A local `.xaml` file that cannot be opened makes `Source` throw `WebException`. |
| `RegisterSource` | method | `static void (Uri source, Func<ResourceDictionary> factory)` | RPF addition: maps a `Source` address to a factory. |
| `BeginInit`, `EndInit` | method | `void ()` | Group many changes into one update. Unpaired calls throw `InvalidOperationException`. |
| `InvalidatesImplicitDataTemplateResources` | property | `bool` | Changes here also refresh data templates chosen by type. |
| `DeferrableContent` | property | `DeferrableContent` | Compiled content that loads later. Reading it gives `null`. Setting it on a filled dictionary throws `InvalidOperationException`. `DeferrableContent` throws `NotSupportedException` when no compiled reader exists. |
| `FindName` | method | `object (string name)` | Limit: always `null`. |
| `RegisterName`, `UnregisterName` | method | `RegisterName`: `void (string name, object scopedElement)`<br>`UnregisterName`: `void (string name)` | Limit: both throw `NotSupportedException`. |
| `OnGettingValue` | method | `protected void (object key, ref object value, out bool canCache)` | Protected: override to change a value as it is read. |

</details>

`RegisterSource` is an RPF addition. It maps a `Source` URI to code that creates the dictionary.

> [!IMPORTANT]
> **Limit: dictionary sources.** `ResourceDictionary.Source` accepts local `.xaml` files, HTTP(S) XAML and package parts you registered. Other sources throw `NotSupportedException`.

> [!WARNING]
> **Watch out: names in dictionaries.** `ResourceDictionary.RegisterName` throws `NotSupportedException`. Use keys, not names.

## System settings and themes

These types read the colors, sizes and fonts the user chose. See [system settings](../platform/system-settings.md) and [themes](../fundamentals/themes.md). Every member of `SystemColors`, `SystemFonts` and `SystemParameters` is listed in [system settings types](system-windows-system-settings.md).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `SystemColors` | class | Gives system colors, brushes and their resource keys. | `WindowBrush`, `WindowTextBrush`, `HighlightBrush`, `AccentColor`, and matching `...Key` members. [All members](system-windows-system-settings.md#systemcolors) |
| `SystemFonts` | class | Gives the system fonts for captions, menus and messages. | `MessageFontFamily`, `MessageFontSize`, `CaptionFontSize`. [All members](system-windows-system-settings.md#systemfonts) |
| `SystemParameters` | class | Gives system sizes and switches. | `WorkArea`, `HighContrast`, `PrimaryScreenWidth`, `MinimumHorizontalDragDistance`, `StaticPropertyChanged`. [All members](system-windows-system-settings.md#systemparameters) |
| `PowerLineStatus` | enum | Says whether the computer has mains power. | Values: `Offline`, `Online`, `Unknown` |
| `ThemeMode` | struct | Chooses light, dark or system colors for the Fluent theme. | `Light`, `Dark`, `System`, `None`, `Value` |
| `FrameworkCompatibilityPreferences` | class | Switches a few old behaviors on or off. | `AreInactiveSelectionHighlightBrushKeysSupported`, `KeepTextBoxDisplaySynchronizedWithTextProperty`, `ShouldThrowOnCopyOrCutFailure` |

`ThemeMode` is experimental, as in WPF. Setting it raises the compiler warning `WPF0001`.

<details>
<summary><code>FrameworkCompatibilityPreferences</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `AreInactiveSelectionHighlightBrushKeysSupported` | property | `static bool` | Turns on colors for inactive selections. `AreInactiveSelectionHighlightBrushKeysSupported` throws `InvalidOperationException` when set too late. |
| `KeepTextBoxDisplaySynchronizedWithTextProperty` | property | `static bool` | Keeps a text box matching its `Text`. `KeepTextBoxDisplaySynchronizedWithTextProperty` throws `InvalidOperationException` when set too late. |
| `ShouldThrowOnCopyOrCutFailure` | property | `static bool` | Reports clipboard failures. `ShouldThrowOnCopyOrCutFailure` throws `InvalidOperationException` when set too late. |

</details>

> [!WARNING]
> **Watch out: compatibility switches lock.** Set `FrameworkCompatibilityPreferences` values at startup. After RPF first reads them, setting one throws `InvalidOperationException`.

## Flow document layout values

These types place figures and columns in a [flow document](../documents/README.md). See [flow documents](../documents/flow-documents.md).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `FigureLength` | struct | Holds the width or height of a figure. | `Value`, `FigureUnitType`, `IsAuto`, `IsPage`, `IsColumn`, `IsContent`, `IsAbsolute` (pixels) |
| `FigureUnitType` | enum | Says how to read a `FigureLength`. | Values: `Auto`, `Pixel`, `Column`, `Content`, `Page` |
| `FigureHorizontalAnchor` | enum | Chooses the left-to-right position of a figure. | Values: `PageLeft`, `PageCenter`, `PageRight`, `ContentLeft`, `ContentCenter`, `ContentRight`, `ColumnLeft`, `ColumnCenter`, `ColumnRight` |
| `FigureVerticalAnchor` | enum | Chooses the top-to-bottom position of a figure. | Values: `PageTop`, `PageCenter`, `PageBottom`, `ContentTop`, `ContentCenter`, `ContentBottom`, `ParagraphTop` |
| `WrapDirection` | enum | Says which sides text can wrap around an object. | Values: `None`, `Left`, `Right`, `Both` |
| `ColumnSpaceDistribution` | enum | Says where leftover column space goes. | Values: `Left`, `Right`, `Between` |
| `LineStackingStrategy` | enum | Says how line height is worked out. | Values: `BlockLineHeight`, `MaxHeight` |

<details>
<summary><code>FigureLength</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `FigureLength` | constructor | `FigureLength(double pixels)`<br>`FigureLength(double value, FigureUnitType type)` | `FigureLength` throws `ArgumentException` for `NaN`, infinity or an unknown unit. `FigureLength` throws `ArgumentOutOfRangeException` for a negative or too large value. |

</details>

## Converters and infrastructure

The XAML reader uses these types. You rarely call them. A type converter turns text in XAML into a value, and turns the value back into text.

Each converter in this table has `CanConvertFrom`, `ConvertFrom`, `CanConvertTo` and `ConvertTo`.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `LengthConverter` | class | Reads lengths such as `10` or `2cm`. | `ConvertFrom` |
| `FontSizeConverter` | class | Reads font sizes. | `ConvertFrom` |
| `ThicknessConverter` | class | Reads a `Thickness`, such as `4,8`. | `ConvertFrom` |
| `CornerRadiusConverter` | class | Reads a `CornerRadius`. | `ConvertFrom` |
| `GridLengthConverter` | class | Reads a `GridLength`, such as `2*`. | `ConvertFrom` |
| `FigureLengthConverter` | class | Reads a `FigureLength`. | `ConvertFrom` |
| `NullableBoolConverter` | class | Reads a `bool?` value. | `ConvertFrom` |
| `DialogResultConverter` | class | Reads a `DialogResult` value. | `ConvertFrom` |
| `PropertyPathConverter` | class | Reads a `PropertyPath`. | `ConvertFrom` |
| `ThemeModeConverter` | class | Reads a `ThemeMode`. | `ConvertFrom` |
| `TemplateBindingExtensionConverter` | class | Converts a `TemplateBindingExtension` for XAML writing. | `ConvertTo` |
| `TemplateBindingExpressionConverter` | class | Converts a template binding expression for XAML writing. | `ConvertTo` |
| `DynamicResourceExtensionConverter` | class | Converts a `DynamicResourceExtension` for XAML writing. | `ConvertTo` |
| `DeferrableContentConverter` | class | Creates `DeferrableContent` from a stream. | `ConvertFrom` |
| `TemplateBindingExpression` | class | Is the live link made by a `TemplateBindingExtension`. | `TemplateBindingExtension` |
