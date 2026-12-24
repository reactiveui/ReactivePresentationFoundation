# System.Windows.Controls: document and frame members

[Docs](../README.md) > [API reference](README.md) > Document and frame members

These are the full member lists for `Frame` and the four document viewers. Their one-row summaries are on [System.Windows.Controls](system-windows-controls.md#pages-documents-and-printing). Members that follow a naming pattern are explained in [member conventions](member-conventions.md).

The members the viewers share with their base class are under [`DocumentViewerBase`](system-windows-controls-primitives.md#document-display).

<details>
<summary><code>Frame</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Source` | property | `Uri?` | The address of the page to show. Default: `null`. |
| `CurrentSource` | property | `Uri?`, read-only | The address of the page showing now. |
| `Navigate` | method | `(Uri source)` returns `bool`<br>`(object content)` returns `bool`<br>`(Uri source, object extraData)` returns `bool`<br>`(object content, object extraData)` returns `bool` | Shows a page given as an address or an object, with optional data. |
| `GoBack`, `GoForward` | method | `()` | Move through the history. Each throws `InvalidOperationException` with no entry to go to, or when the frame uses its parent's journal. |
| `CanGoBack`, `CanGoForward` | property | `bool`, read-only | Whether there is a page to move to. |
| `BackStack`, `ForwardStack` | property | `IEnumerable`, read-only | The history entries in each direction. |
| `AddBackEntry` | method | `(CustomContentState state)` | Adds a history entry that restores your own state. Throws `InvalidOperationException` with no content, or with no state to save. |
| `RemoveBackEntry` | method | `()` returns `JournalEntry?` | Removes the newest back entry and returns it. |
| `Refresh` | method | `()` | Loads the current page again. |
| `StopLoading` | method | `()` | Cancels a load in progress. |
| `JournalOwnership` | property | `JournalOwnership` | Whether the frame keeps its own history or shares its parent's. Default: `Automatic`. |
| `NavigationUIVisibility` | property | `NavigationUIVisibility` | When the back and forward buttons show. Default: `Automatic`. |
| `NavigationService` | property | `NavigationService`, read-only | The object that does the navigation. |
| `SandboxExternalContent` | property | `bool` | Shows XAML from outside your app in a web browser control instead of loading it. Default: `false`. |
| `BaseUri` | property | `Uri?` | Protected. The address that relative addresses start from. |
| `Navigating`, `Navigated` | event | `Navigating`: `NavigatingCancelEventHandler`<br>`Navigated`: `NavigatedEventHandler` | A move is about to happen, or happened. |
| `NavigationProgress`, `LoadCompleted` | event | `NavigationProgress`: `NavigationProgressEventHandler`<br>`LoadCompleted`: `LoadCompletedEventHandler` | Loading reports progress, or finished. |
| `NavigationFailed`, `NavigationStopped` | event | `NavigationFailed`: `NavigationFailedEventHandler`<br>`NavigationStopped`: `NavigationStoppedEventHandler` | Loading failed, or was canceled. |
| `FragmentNavigation` | event | `FragmentNavigationEventHandler` | A move to a named part of a page is happening. |
| `ContentRendered` | event | `EventHandler?` | The new content has been drawn. |

</details>

<details>
<summary><code>DocumentViewer</code> members</summary>

The members shared with the base class are under [`DocumentViewerBase`](system-windows-controls-primitives.md#document-display).

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Zoom` | property | `double` | The page size as a percent. Default: `100`. It is held between `5` and `5000`. A non-finite value throws `ArgumentException`. |
| `IncreaseZoom`, `DecreaseZoom` | method | `()` | Make the pages larger or smaller. |
| `CanIncreaseZoom`, `CanDecreaseZoom` | property | `bool`, read-only | Whether the zoom can change further. |
| `FitToWidth`, `FitToHeight` | method | `()` | Zoom so a page fills the width or height. |
| `FitToMaxPagesAcross` | method | `()`<br>`(int pagesAcross)` | Zooms so a number of pages fit side by side. A number outside `1` to `32` throws `ArgumentOutOfRangeException`. |
| `MaxPagesAcross` | property | `int` | The most pages shown side by side. Default: `1`. |
| `ViewThumbnails` | method | `()` | Zooms out to show many small pages. |
| `FitToWidthCommand`, `FitToHeightCommand`, `FitToMaxPagesAcrossCommand`, `ViewThumbnailsCommand` | property | `RoutedUICommand`, read-only | The commands behind those four methods. |
| `OnFitToMaxPagesAcrossCommand` | protected method | `()`<br>`(int pagesAcross)` | Handles the command. A number outside `1` to `32` throws `ArgumentOutOfRangeException`. |
| `HorizontalPageSpacing`, `VerticalPageSpacing` | property | `double` | The gap between pages. Default: `10`. A negative value throws `ArgumentException`. |
| `ShowPageBorders` | property | `bool` | Draws an edge around each page. Default: `true`. |
| `HorizontalOffset`, `VerticalOffset` | property | `double` | The scroll position. Default: `0`. |
| `ExtentWidth`, `ExtentHeight` | property | `double`, read-only | The size of all the pages together. |
| `ViewportWidth`, `ViewportHeight` | property | `double`, read-only | The size of the visible area. |
| `MoveUp`, `MoveDown`, `MoveLeft`, `MoveRight` | method | `()` | Scroll one small step. |
| `ScrollPageUp`, `ScrollPageDown`, `ScrollPageLeft`, `ScrollPageRight` | method | `()` | Scroll one visible area. |
| `CanMoveUp`, `CanMoveDown`, `CanMoveLeft`, `CanMoveRight` | property | `bool`, read-only | Whether there is more to scroll to. |
| `Find` | method | `()` | Opens the search bar, or finds the next match. |

</details>

<details>
<summary><code>FlowDocumentReader</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Document` | property | `FlowDocument?` | The flow document to show. Default: `null`. |
| `ViewingMode` | property | `FlowDocumentReaderViewingMode` | One page, two pages or scrolling. Default: `Page`. |
| `SwitchViewingMode` | method | `(FlowDocumentReaderViewingMode viewingMode)` | Changes the view. An undefined mode throws `InvalidEnumArgumentException`. |
| `SwitchViewingModeCore` | method | `(FlowDocumentReaderViewingMode viewingMode)` | Protected. Does the work of the change. |
| `SwitchViewingModeCommand` | field | `RoutedUICommand` | The command behind the view buttons. |
| `OnSwitchViewingModeCommand` | protected method | `(FlowDocumentReaderViewingMode viewingMode)` | Handles the command. An undefined mode throws `InvalidEnumArgumentException`. |
| `IsPageViewEnabled`, `IsTwoPageViewEnabled`, `IsScrollViewEnabled` | property | `bool` | Which views the user can pick. Default: `true`. |
| `IsFindEnabled`, `IsPrintEnabled` | property | `bool` | Turn searching and printing on or off. Default: `true`. |
| `PageNumber`, `PageCount` | property | `int`, read-only | The page showing, and how many pages there are. |
| `CanGoToPage`, `CanGoToNextPage`, `CanGoToPreviousPage` | method and property | `CanGoToPage`: `(int pageNumber)` returns `bool`<br>`CanGoToNextPage`, `CanGoToPreviousPage`: `bool`, read-only | Whether a page can be shown. |
| `Zoom` | property | `double` | The text size as a percent. Default: `100`. It is held between `MinZoom` and `MaxZoom`. |
| `MinZoom`, `MaxZoom` | property | `double` | The smallest and largest zoom. Defaults: `80` and `200`. Zero or less throws `ArgumentException`. |
| `ZoomIncrement` | property | `double` | How much one zoom step changes. Default: `10`. Zero or less throws `ArgumentException`. |
| `IncreaseZoom`, `DecreaseZoom` | method | `()` | Zoom one step. |
| `CanIncreaseZoom`, `CanDecreaseZoom` | property | `bool`, read-only | Whether the zoom can change further. |
| `Selection` | property | `TextSelection?`, read-only | The text the user selected. |
| `SelectionBrush` | property | `Brush?` | The selection color. Default: the system highlight color. |
| `SelectionOpacity` | property | `double` | How see-through the selection is. Default: `0.4`. A value outside `0` to `1` throws `ArgumentException`. |
| `IsSelectionActive` | property | `bool`, read-only | Whether the reader has the selection the user is working with. The default is `false`. |
| `IsInactiveSelectionHighlightEnabled` | property | `bool` | Keeps the selection highlighted when not active. Default: `false`. |
| `Find` | method | `()` | Opens the search bar, or finds the next match. |
| `Print`, `CancelPrint` | method | `()` | Print the document, or stop the print job. |

</details>

<details>
<summary><code>FlowDocumentPageViewer</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Zoom` | property | `double` | The text size as a percent. Default: `100`. It is held between `MinZoom` and `MaxZoom`. |
| `MinZoom`, `MaxZoom` | property | `double` | The smallest and largest zoom. Defaults: `80` and `200`. Zero or less throws `ArgumentException`. |
| `ZoomIncrement` | property | `double` | How much one zoom step changes. Default: `10`. Zero or less throws `ArgumentException`. |
| `IncreaseZoom`, `DecreaseZoom` | method | `()` | Zoom one step. |
| `CanIncreaseZoom`, `CanDecreaseZoom` | property | `bool`, read-only | Whether the zoom can change further. |
| `Selection` | property | `TextSelection`, read-only | The text the user selected. |
| `SelectionBrush` | property | `Brush?` | The selection color. Default: the system highlight color. |
| `SelectionOpacity` | property | `double` | How see-through the selection is. Default: `0.4`. A value outside `0` to `1` throws `ArgumentException`. |
| `IsSelectionActive` | property | `bool`, read-only | Whether the viewer has the selection the user is working with. The default is `false`. |
| `IsInactiveSelectionHighlightEnabled` | property | `bool` | Keeps the selection highlighted when not active. Default: `false`. |
| `Find` | method | `()` | Opens the search bar, or finds the next match. |

</details>

<details>
<summary><code>FlowDocumentScrollViewer</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Document` | property | `FlowDocument?` | The flow document to show. Default: `null`. |
| `IsToolBarVisible` | property | `bool` | Shows the bar with zoom buttons. Default: `false`. |
| `HorizontalScrollBarVisibility`, `VerticalScrollBarVisibility` | property | `ScrollBarVisibility` | When each scroll bar shows. Default: `Auto`. |
| `Zoom` | property | `double` | The text size as a percent. Default: `100`. It is held between `MinZoom` and `MaxZoom`. |
| `MinZoom`, `MaxZoom` | property | `double` | The smallest and largest zoom. Defaults: `80` and `200`. Zero or less throws `ArgumentException`. |
| `ZoomIncrement` | property | `double` | How much one zoom step changes. Default: `10`. Zero or less throws `ArgumentException`. |
| `IncreaseZoom`, `DecreaseZoom` | method | `()` | Zoom one step. |
| `CanIncreaseZoom`, `CanDecreaseZoom` | property | `bool`, read-only | Whether the zoom can change further. |
| `IsSelectionEnabled` | property | `bool` | Lets the user select text. Default: `true`. |
| `Selection` | property | `TextSelection?`, read-only | The text the user selected. |
| `SelectionBrush` | property | `Brush?` | The selection color. Default: the system highlight color. |
| `SelectionOpacity` | property | `double` | How see-through the selection is. Default: `0.4`. A value outside `0` to `1` throws `ArgumentException`. |
| `IsSelectionActive` | property | `bool`, read-only | Whether the viewer has the selection the user is working with. The default is `false`. |
| `IsInactiveSelectionHighlightEnabled` | property | `bool` | Keeps the selection highlighted when not active. Default: `false`. |
| `Find` | method | `()` | Opens the search bar, or finds the next match. |
| `Print`, `CancelPrint` | method | `()` | Print the document, or stop the print job. |

</details>

## See also

- [System.Windows.Controls](system-windows-controls.md)
- [Document viewers](../controls/document-viewers.md)
- [Frame and Page](../controls/frame-and-page.md)
