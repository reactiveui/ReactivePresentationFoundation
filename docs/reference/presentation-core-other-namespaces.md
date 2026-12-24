# Other PresentationCore namespaces

[Docs](../README.md) > [API reference](README.md) > Other PresentationCore namespaces

This page lists the smaller namespaces of the `PresentationCore` library. They cover documents, native window interop, XAML markup, resource addresses and diagnostics. [Member conventions](member-conventions.md) explains shared member patterns.

## System.Windows.Documents

These types split a document into pages with a [paginator](../documents/paginators.md). Most types for flowing text, such as `FlowDocument`, are in `PresentationFramework`.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `IDocumentPaginatorSource` | interface | A document that can hand out a paginator. | `DocumentPaginator` |
| `DocumentPaginator` | abstract class | Returns the pages of a document. | `GetPage`, `GetPageAsync`, `PageCount`, `PageSize`, `ComputePageCount`, `ComputePageCountCompleted` (raised when `ComputePageCountAsync` ends) |
| `DynamicDocumentPaginator` | abstract class | A paginator that also finds which page a piece of content is on. | `GetPageNumber`, `GetPagePosition`, `IsBackgroundPaginationEnabled`, `GetObjectPosition` (where an object is), `GetPageNumberAsync`, `PaginationCompleted` (raised when layout ends) |
| `DocumentPage` | class | One page: a visual and its size. `DocumentPage.Missing` means there is no page. Reading `Size` throws `InvalidOperationException` while RPF is computing bounds and the page was made without a size. | `Visual`, `Size`, `ContentBox`, `BleedBox`, `PageDestroyed` (raised on `Dispose`), `SetVisual`, `SetContentBox` and `SetBleedBox` (protected, for derived pages) |
| `ContentPosition` | abstract class | A place in a document. | `ContentPosition.Missing` |

### Pagination events

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `GetPageCompletedEventArgs` | class | Returns the page asked for with `GetPageAsync`. | `DocumentPage`, `PageNumber` |
| `GetPageCompletedEventHandler` | delegate | Handles `GetPageCompleted`. | Takes the sender and `GetPageCompletedEventArgs`. |
| `GetPageNumberCompletedEventArgs` | class | Returns the page number of a position. | `ContentPosition`, `PageNumber` |
| `GetPageNumberCompletedEventHandler` | delegate | Handles `GetPageNumberCompleted`. | Takes the sender and `GetPageNumberCompletedEventArgs`. |
| `PagesChangedEventArgs` | class | Says which pages changed. | `Start`, `Count` |
| `PagesChangedEventHandler` | delegate | Handles `PagesChanged`. | Takes the sender and `PagesChangedEventArgs`. |
| `PaginationProgressEventArgs` | class | Says which pages have been laid out so far. | `Start`, `Count` |
| `PaginationProgressEventHandler` | delegate | Handles `PaginationProgress`. | Takes the sender and `PaginationProgressEventArgs`. |

## System.Windows.Interop

[Windows interop](../platform/interop.md) explains native windows and handles, and what works on each system. Most apps need none of these types.

### Windows

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `HwndSource` | class | Shows RPF content inside a native window. | `RootVisual`, `Handle`, `AddHook`, `SizeToContent`, `FromHwnd`, `Dispose` (more below) |
| `HwndSourceParameters` | struct | Settings for a new `HwndSource`. | `WindowName`, `Width`, `Height`, `ParentWindow`, `SetPosition`, `SetSize` (more below) |
| `HwndSourceHook` | delegate | Sees Windows messages of the window. | Takes the handle, message and parameters, and a `handled` flag. |
| `HwndTarget` | class | The drawing surface of a window. `BackgroundColor`, `RenderMode` and `UsesPerPixelOpacity` throw `ObjectDisposedException` after `Dispose`. Reading `RenderMode` does not throw. `RenderMode` throws `InvalidEnumArgumentException` for an unknown value, and the `HwndTarget` constructor throws `ArgumentException` for a zero handle. | `BackgroundColor`, `RenderMode`, `UsesPerPixelOpacity` |
| `IWin32Window` | interface | Anything that has a window handle. | `Handle` |
| `RenderMode` | enum | Whether drawing may use the graphics card. | Values: `Default`, `SoftwareOnly` |

<details>
<summary><code>HwndSource</code> members</summary>

Most members throw `ObjectDisposedException` after `Dispose`.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Handle` | property | `nint` | The window handle. |
| `RootVisual` | property | `Visual?` | The content of the window. |
| `CompositionTarget` | property | `HwndTarget` | The drawing surface. |
| `SizeToContent` | property | `SizeToContent` | Sizes the window to its content. An unknown value throws `InvalidEnumArgumentException`. Throws `ObjectDisposedException` after `Dispose`. |
| `UsesPerPixelOpacity` | property | `bool` | `true` when parts of the window can be see-through. |
| `RestoreFocusMode` | property | `RestoreFocusMode` | Says if focus returns when the window is used again. Default: `Auto`. |
| `AcquireHwndFocusInMenuMode` | property | `bool` | Says if the window takes focus while a menu is open. |
| `DefaultAcquireHwndFocusInMenuMode` | property | `bool` | The value new sources start with. Default: `true`. |
| `ChildKeyboardInputSinks` | property | `IEnumerable<IKeyboardInputSink>` | The keyboard sinks registered inside this window. |
| `AddHook`, `RemoveHook` | method | `void AddHook(HwndSourceHook hook)`, `void RemoveHook(HwndSourceHook hook)` | Adds or removes a message hook. A `null` hook throws `ArgumentNullException`. Limit: Linux and macOS send no messages. `AddHook` throws `ObjectDisposedException` after `Dispose`. |
| `FromHwnd` | method | `HwndSource? FromHwnd(nint hwnd)` | Finds the live source with a handle. A zero handle throws `ArgumentOutOfRangeException`. |
| `CreateHandleRef` | method | `HandleRef CreateHandleRef()` | Pairs the handle with this object for native calls. |
| `KeyboardInputSiteCore`, `RegisterKeyboardInputSinkCore`, `HasFocusWithinCore`, `TabIntoCore`, `TranslateAcceleratorCore`, `TranslateCharCore` | method | `IKeyboardInputSite RegisterKeyboardInputSinkCore(IKeyboardInputSink sink)`, `bool TabIntoCore(TraversalRequest request)`, `bool TranslateAcceleratorCore(ref MSG msg, ModifierKeys modifiers)` | Protected members behind `IKeyboardInputSink`. `RegisterKeyboardInputSinkCore` throws `ArgumentException` for a sink that already has a site. A sink registered here twice does not throw. |
| `Dispose` | method | `void Dispose()` | Closes the window. |
| `AutoResized` | event | `AutoResizedEventHandler?` | The window resized to fit its content. |
| `SizeToContentChanged` | event | `EventHandler?` | `SizeToContent` changed. |
| `DpiChanged` | event | `HwndDpiChangedEventHandler?` | The window moved to a screen with a new scale. |
| `Disposed` | event | `EventHandler?` | The source was closed. |

</details>

<details>
<summary><code>HwndSourceParameters</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `WindowName` | property | `string` | The window title. |
| `Width`, `Height` | property | `int` | The window size. Default: 1. |
| `PositionX`, `PositionY` | property | `int` | The position. Default: `int.MinValue`, meaning the system chooses. |
| `SetPosition`, `SetSize` | method | `void SetPosition(int x, int y)`, `void SetSize(int width, int height)` | Sets both values at once. |
| `HasAssignedSize` | property | `bool` | `true` when you set a size. |
| `ParentWindow` | property | `nint` | The handle of the parent window. |
| `HwndSourceHook` | property | `HwndSourceHook` | A message hook to add at creation. |
| `WindowStyle` | property | `int` | Win32 window style bits. Default: `0x12CF0000`. RPF always adds the clip-children bit. |
| `ExtendedWindowStyle`, `WindowClassStyle` | property | `int` | Other Win32 style bits. Limit: Linux and macOS ignore style bits. |
| `UsesPerPixelOpacity`, `UsesPerPixelTransparency` | property | `bool` | Lets parts of the window be see-through. Setting both makes creation throw `InvalidOperationException`. |
| `AdjustSizingForNonClientArea` | property | `bool` | Treats the size as the content area, without the frame. |
| `RestoreFocusMode` | property | `RestoreFocusMode` | Copied to the source. Default: `Auto`. |
| `AcquireHwndFocusInMenuMode` | property | `bool` | Copied to the source. |
| `TreatAncestorsAsNonClientArea`, `TreatAsInputRoot` | property | `bool` | Limit: RPF stores these but does not read them. |

</details>

> [!WARNING]
> **Watch out: hooks are silent outside Windows.** You can add an `HwndSourceHook` on Linux or macOS, but nothing calls it.

### Images and cursors from native data

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `Imaging` | class | Makes a bitmap from a native handle or shared memory. `CreateBitmapSourceFromHBitmap`, `CreateBitmapSourceFromHIcon` and `CreateBitmapSourceFromMemorySection` throw `ArgumentException` for a handle they cannot read. `CreateBitmapSourceFromMemorySection` throws `ArgumentOutOfRangeException` for a bad size, offset or stride. | `CreateBitmapSourceFromHBitmap`, `CreateBitmapSourceFromHIcon`, `CreateBitmapSourceFromMemorySection` |
| `InteropBitmap` | class | A bitmap over shared memory. `Invalidate` throws `ArgumentOutOfRangeException` for a rectangle outside the bitmap. | `Invalidate` |
| `CursorInteropHelper` | class | Makes a cursor from a native handle. `Create` throws `ArgumentOutOfRangeException` when your own `INativeCursorHandleReader` reports a size of zero or less. | `Create` |
| `D3DImage` | class | Shows a Direct3D 9 surface, which is a Windows graphics object. `SetBackBuffer`, `AddDirtyRect` and `Unlock` throw `InvalidOperationException` when the image is not locked, and `AddDirtyRect` also when there is no back buffer. | `Lock`, `TryLock` (throws `ArgumentOutOfRangeException` for `Duration.Automatic`), `SetBackBuffer`, `AddDirtyRect`, `Unlock`, `IsFrontBufferAvailable`, `IsFrontBufferAvailableChanged`, `PixelWidth`, `PixelHeight`, `CopyBackBuffer` (protected, copies the surface to a bitmap) |
| `D3DResourceType` | enum | The kind of Direct3D surface. | Values: `IDirect3DSurface9` |

> [!IMPORTANT]
> **Limit: several of these need Windows.** `HBITMAP` and `HICON` methods and `D3DImage` surfaces throw `PlatformNotSupportedException` elsewhere. `CursorInteropHelper.Create` also throws on Linux.

To show pixels that you made yourself on every system, use [`WriteableBitmap`](../graphics/images-and-bitmaps.md) instead.

## System.Windows.Markup

See [XAML](../fundamentals/xaml.md).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `IAddChild` | interface | Lets an object receive child objects and text written in XAML. | `AddChild`, `AddText` |
| `XmlLanguage` | class | A language tag such as `en-US`, used by the `Language` property of elements. | `GetLanguage` (throws for a badly formed tag), `IetfLanguageTag`, `GetSpecificCulture`, `GetEquivalentCulture`, `Empty` |
| `XmlLanguageConverter` | class | Reads a language tag from XAML text. | Standard converter methods. |

## System.Windows.Navigation

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `BaseUriHelper` | class | Finds the base address that relative addresses of an element start from. | `GetBaseUri`, `BaseUriProperty` (the attached property that stores the address) |

See [Navigation](../fundamentals/navigation.md) for pages and frames.

## System.Windows.Resources

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `AssemblyAssociatedContentFileAttribute` | class | Records a loose file that belongs with your app. Build tools add it. | `RelativeContentFilePath` |

See [Resources](../fundamentals/resources.md).

## System.IO.Packaging

These types let .NET open [pack URIs](../fundamentals/resources.md). You usually just write the address and let RPF load it.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `PackageStore` | class | Keeps open packages so that pack URIs can find them. `AddPackage` throws `ArgumentException` when the address is already in use. | `AddPackage`, `GetPackage`, `RemovePackage` |
| `PackWebRequestFactory` | class | Creates requests for `pack:` addresses. | `Create` |
| `PackWebRequest` | class | A request for one part named by a pack URI. `GetInnerRequest` throws `NotSupportedException` for a package address scheme that no request type serves. | `GetInnerRequest` |
| `PackWebResponse` | class | The answer, with the part's content. `InnerResponse` throws `ObjectDisposedException` after the response is closed. | `InnerResponse` |

`PackWebRequest` builds on `WebRequest`, an old .NET networking type. For your own web calls, use `HttpClient`.

## System.Windows.Diagnostics

These types are for developer tools that watch the element tree.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `VisualDiagnostics` | class | Reports changes to the visual tree. | `EnableVisualTreeChanged`, `VisualTreeChanged`, `DisableVisualTreeChanged`, `GetXamlSourceInfo` |
| `VisualTreeChangeEventArgs` | class | Says which child was added or removed. | `Parent`, `Child`, `ChildIndex`, `ChangeType` |
| `VisualTreeChangeType` | enum | The kind of change. | Values: `Add`, `Remove` |
| `XamlSourceInfo` | class | The file and line where an object was written. | `SourceUri`, `LineNumber`, `LinePosition` |

Call `EnableVisualTreeChanged` before you expect events. By default, changing the visual tree inside the event handler throws an error.

> [!IMPORTANT]
> **Limit: there is no XAML source information.** `GetXamlSourceInfo` always returns `null`.
