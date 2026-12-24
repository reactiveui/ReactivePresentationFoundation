# Frame and Page

[Docs](../README.md) > [Controls](README.md) > Frame and Page

**In one line:** a `Frame` shows one `Page` at a time and lets the user go back and forward.

A `Page` is a screen of content that you can move to. A `Frame` is the area that shows it and remembers where you have been. Moving between pages is called navigation.

`Frame` and `Page` give a desktop app browser-style back and forward. Few new WPF apps use them. RPF supports them because WPF has them.

> [!TIP]
> The usual way now is to **bind a [ContentControl](content-control.md)** to the current view model.

```xml
<ContentControl Content="{Binding CurrentPage}" />
```

A data template for each view model type chooses the screen. See [pick a template from the type of data](content-control.md#pick-a-template-from-the-type-of-data). Use the rest of this page for an app that already uses pages, or one that needs a page history.

## Show a first page

Create the frame in C#, in your window's constructor.

> [!IMPORTANT]
> **Limit: `Frame` and `KeepAlive` need C#.** The portable XAML compiler does not accept the `Frame` element or the `KeepAlive` attribute yet.

```csharp
Host = new Frame();
Content = Host;
Host.Navigate(new Uri("HomePage.xaml", UriKind.Relative));
```

`Host` is a `Frame` property of your window. The `Uri` names the XAML file of the page.

```xml
<!-- HomePage.xaml -->
<Page x:Class="MyApp.HomePage"
      xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
      xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
      Title="Home">
    <Button Content="Settings" Click="OnSettings" />
</Page>
```

## Go to another page

Inside a page, use its `NavigationService`. This is the object that moves between pages.

```csharp
private void OnSettings(object sender, RoutedEventArgs e) =>
    NavigationService.Navigate(new Uri("SettingsPage.xaml", UriKind.Relative));
```

You can pass an object instead, which lets you set it up first.

```csharp
NavigationService.Navigate(new SettingsPage(settings));
```

## Go back and forward

A frame keeps a journal. The journal is the list of pages you visited.

```csharp
if (Host.CanGoBack)
{
    Host.GoBack();
}
```

`NavigationUIVisibility` controls whether the frame shows its own back and forward buttons. Use `Visible`, `Hidden` or `Automatic`.

## Keep a page alive

```csharp
public HomePage()
{
    InitializeComponent();
    KeepAlive = true;
}
```

With `KeepAlive`, going back returns the same page object, with its contents.

## Most used members

| Member | What it does |
| --- | --- |
| `Source` | The page to load, as a URI. |
| `Navigate(...)` | Moves to a page or object. |
| `GoBack()`, `GoForward()` | Moves through the journal. |
| `CanGoBack`, `CanGoForward` | Whether that is possible. |
| `Navigating`, `Navigated`, `NavigationFailed` | Raised around a move. |
| `Page.Title` | The page name shown in the journal. |
| `Page.KeepAlive` | Reuses the page object. |

## Observe it reactively

This example enables the back button and shows navigation errors.

```csharp
using ReactiveUI.Primitives;

var back = Host.ObserveCanGoBack()
    .Subscribe(canGoBack => backButton.IsEnabled = canGoBack);

var failures = Host.ObserveNavigationFailed()
    .Subscribe(e =>
    {
        e.Handled = true;
        statusText.Text = e.Exception.Message;
    });
```

## Return a result from a page

`PageFunction<T>` is a page that returns a value to the page that opened it. Call `OnReturn` with a `ReturnEventArgs<T>` to finish. The caller handles its `Return` event.

It is rarely used. In new code, ask the question in a [dialog window](window.md#ask-a-question-and-wait-for-the-answer).

## Use a window that navigates

`NavigationWindow` is a window with a frame and back and forward buttons built in.

```csharp
var wizard = new NavigationWindow { Title = "Setup" };
wizard.Navigate(new WelcomePage());
wizard.Show();
```

## Go deeper

The types are [`Frame` and `Page`](../reference/system-windows-controls.md), and [`NavigationService` and `NavigationWindow`](../reference/presentation-framework-other-namespaces.md).

### How it works

A `Frame` and a `NavigationWindow` each own a `NavigationService`. A relative URI resolves against the application's own resources, unless the frame has a base URI.

| Destination | How it loads |
| --- | --- |
| Compiled XAML page in your application | Created at once. |
| Application resource, or a `pack://siteoforigin:,,,/` file | Read at once. |
| `file:` URI | Read at once. |
| `http:` or `https:` URI | Fetched in the background, then shown on the UI thread. |
| HTML content | Shown in a `WebBrowser`. |

Events come in this order for a URI:

1. `Navigating`. Set `e.Cancel` to stop, which raises `NavigationStopped` instead.
2. `NavigationProgress`, after the content is read.
3. The journal is updated and the content is shown.
4. `Navigated`.
5. Saved custom state is replayed, and a `PageFunction` runs `Start()`.
6. `LoadCompleted`.
7. `FragmentNavigation`, if the URI ends in `#name`.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    navigate(["1. You call Navigate"]):::neutral
    navigating(["2. Navigating is raised"]):::neutral
    cancel{"Did a handler set<br/>e.Cancel?"}:::neutral
    stopped(["NavigationStopped is raised"]):::neutral
    shown(["3. The history is updated<br/>and the page is shown"]):::view
    navigated(["4. Navigated is raised"]):::neutral
    loaded(["5. LoadCompleted is raised"]):::neutral
    navigate --> navigating --> cancel
    cancel -->|"yes"| stopped
    cancel -->|"no"| shown
    shown --> navigated --> loaded
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

A `Frame` raises `ContentRendered` later, at render priority. A navigation to an object skips `NavigationProgress`. Each service event also reaches `Application`.

### The journal

An entry keeps the page object when you navigated to an object, or when `KeepAlive` is `true`. Otherwise it keeps the URI, and going back creates a new page.

A new navigation clears the forward list. The back and forward menus show nine entries at most. The entry name comes from custom state, then the attached `JournalEntry.Name`, then `Page.Title`.

To save state for a page that is created again, implement `IProvideCustomContentState`. Or call `AddBackEntry` with your own `CustomContentState`.

`JournalOwnership` decides which history a `Frame` uses:

| Value | History |
| --- | --- |
| `Automatic` | The parent navigator's history if there is one, else its own. |
| `OwnsJournal` | Its own. |
| `UsesParentJournal` | The parent's. |

### Every option

| Member | Type | Default | Effect |
| --- | --- | --- | --- |
| `Frame.NavigationUIVisibility` | `NavigationUIVisibility` | `Automatic` | With `Automatic`, buttons show only when `JournalOwnership` is `OwnsJournal`. |
| `Frame.JournalOwnership` | `JournalOwnership` | `Automatic` | Which history it uses. |
| `SandboxExternalContent` | `bool` | `false` | Shows XAML from outside the application in a browser instead of parsing it. |
| `NavigationWindow.ShowsNavigationUI` | `bool` | `true` | Shows the back and forward bar. |
| `Page.KeepAlive` | `bool` | `false` | Keeps the page object in the history. |
| `Page.Title` | `string` | Empty | The name in the history. |
| `Page.WindowTitle`, `WindowWidth`, `WindowHeight` | | Not set | Change the host window. |
| `PageFunctionBase.RemoveFromJournal` | `bool` | `true` | Leaves the page out of the history. |

`SandboxExternalContent` applies to `Frame.Navigate` and `Source`. `NavigationService.Navigate` does not read it.

### Keyboard

The navigators handle these commands. Each command has its own gestures.

| Command | Keys |
| --- | --- |
| `BrowseBack` | Alt+Left, or the browser back key |
| `BrowseForward` | Alt+Right, or the browser forward key |
| `Refresh` | F5, or the browser refresh key |
| `BrowseStop` | The browser stop key |

### Exceptions and edge cases

| Exception | Condition |
| --- | --- |
| `InvalidOperationException` | `GoBack` or `GoForward` with an empty history. |
| `InvalidOperationException` | `Frame.GoBack` when the frame uses its parent's history. |
| `InvalidOperationException` | Adding XAML child content to a `Frame`. |
| `InvalidOperationException` | `AddBackEntry` with no content, or with no state to save. |
| `InvalidOperationException` | Reading `Page.ShowsNavigationUI` before the page is in a window, if you never set it. |
| `FileNotFoundException` | The destination does not exist and `NavigationFailed` was not handled. |
| `NotSupportedException` | The URI scheme is not supported and `NavigationFailed` was not handled. |

A failed web request with no handler throws on the UI thread, not from `Navigate`.

> [!WARNING]
> **Watch out: a navigation inside a navigation is ignored.** `Navigate`, `GoBack` and `OnReturn` do nothing while `Navigating`, `Navigated`, `LoadCompleted` or `Start()` runs. Post the call with `Dispatcher.BeginInvoke`.

Setting `Source` to `null` does nothing. Setting `Content` on a `Frame` navigates to that object.

### Page functions

`OnReturn` raises `Return` and then goes back one entry. The handler runs on the object that subscribed. If the calling page is created again from its URI, the new page does not see the result. Set `KeepAlive` on the caller.

### Extend or replace it

A `Frame` template shows content in a `ContentPresenter` named `PART_FrameCP`. A `NavigationWindow` template uses `PART_NavWinCP`.

### Differences from WPF

- Local navigation is synchronous. The content is set before `Navigate` returns.
- The history does not save and restore control values, such as typed text or `IsExpanded`.
- A `#name` fragment raises `FragmentNavigation`. Only fixed documents scroll to the name on their own.

### Source

- `src/RPF.PresentationFramework/Frame.cs`
- `src/RPF.PresentationFramework/Page.cs`
- `src/RPF.PresentationFramework/Navigation/`

## See also

- [Navigation](../fundamentals/navigation.md)
- [Window](window.md)
