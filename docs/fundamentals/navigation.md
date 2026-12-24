# Navigation

[Docs](../README.md) > [Fundamentals](README.md) > Navigation

**In one line:** navigation shows one page at a time in a window, with Back and Forward.

A `Page` is a screen of content. A `Frame` is a control that shows one page and remembers where you have been. RPF supports them because WPF has them.

> [!TIP]
> **Prefer swapping view models.** For new apps, it is usually better to [swap them in one window](#swap-screens-without-pages). Many desktop apps do this.

> [!IMPORTANT]
> **Limit: create `Frame` in C#.** The portable XAML compiler does not accept `Frame` yet.

## Swap screens without pages

Give each screen its own view model and [data template](../data/data-templates.md). A [content control](../controls/content-control.md) then shows the current one.

```xml
<Window.Resources>
    <DataTemplate DataType="{x:Type local:HomeViewModel}">
        <Button Content="Details" Command="{Binding ShowDetails}" />
    </DataTemplate>
    <DataTemplate DataType="{x:Type local:DetailsViewModel}">
        <TextBlock Text="{Binding Summary}" />
    </DataTemplate>
</Window.Resources>

<ContentControl Content="{Binding CurrentPage}" />
```

To change screens, set `CurrentPage` to another view model and raise `PropertyChanged`. See [data binding](../data/data-binding.md). The rest of this page covers `Frame` and `Page`.

## Show a page in a window

Write a page as a XAML file with a `Page` root.

`Pages/HomePage.xaml`:

```xml
<Page x:Class="HelloApp.Pages.HomePage"
      xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
      xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
      Title="Home">
    <StackPanel Margin="16">
        <TextBlock Text="Welcome" />
        <Button Content="Details" Click="OnDetails" />
    </StackPanel>
</Page>
```

```csharp
using System.Windows;
using System.Windows.Controls;

namespace HelloApp.Pages;

public partial class HomePage : Page
{
    public HomePage() => InitializeComponent();

    private void OnDetails(object sender, RoutedEventArgs e) =>
        NavigationService?.Navigate(new DetailsPage());
}
```

Create a `Frame` in your window and navigate to the first page:

```csharp
var frame = new Frame();
Content = frame;
frame.Navigate(new Uri("Pages/HomePage.xaml", UriKind.Relative));
```

`Frame` is in `System.Windows.Controls`.

A page reaches its frame through `NavigationService`. That is the object that moves between pages.

## Choose where to navigate

```csharp
frame.Navigate(new DetailsPage());
frame.Navigate(new Uri("Pages/DetailsPage.xaml", UriKind.Relative));
```

Navigating by URI creates a new page each time. Navigating with an object keeps that object.

> [!NOTE]
> **URI navigation needs a parameterless constructor.** Make it public on the page.

> [!WARNING]
> **Watch out: going back can lose what the user typed.** A page opened by URI is created again. Call `JournalEntry.SetKeepAlive(page, true)` to keep the same page object.

## Go back and forward

The journal is the list of pages you have visited.

```csharp
if (frame.CanGoBack)
{
    frame.GoBack();
}
```

`GoForward`, `Refresh` and `RemoveBackEntry` are also available.

## Use a NavigationWindow

A `NavigationWindow` is a window with a built-in frame and Back and Forward buttons. A `StartupUri` that points at a page opens one for you.

```xml
<Application x:Class="HelloApp.App"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             StartupUri="Pages/HomePage.xaml" />
```

## Link to another page

A `Hyperlink` with `NavigateUri` moves the surrounding frame when clicked.

```xml
<TextBlock>
    <Hyperlink NavigateUri="DetailsPage.xaml">Show the details</Hyperlink>
</TextBlock>
```

> [!WARNING]
> **Watch out: links outside a frame do nothing.** Handle `RequestNavigate` yourself.

For example, open a web address in the user's browser:

```csharp
link.RequestNavigate += (_, e) =>
{
    using var process = Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
    e.Handled = true;
};
```

## Watch navigation

The example observes each completed move and sets the title.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    start(["1. Navigating"]):::view
    cancel{"Did a handler set Cancel?"}:::neutral
    stopped(["NavigationStopped"]):::neutral
    load{"2. Did the content load?"}:::neutral
    failed(["NavigationFailed"]):::neutral
    done(["3. Navigated"]):::model
    finished(["4. LoadCompleted"]):::view
    start --> cancel
    cancel -->|"yes"| stopped
    cancel -->|"no"| load
    load -->|"no"| failed
    load -->|"yes"| done
    done --> finished
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

| Event | When |
| --- | --- |
| `Navigating` | Before a move. Set `Cancel` to stop it. |
| `Navigated` | The new content has been found. |
| `LoadCompleted` | The content has finished loading. |
| `NavigationFailed` | The content could not be loaded. |
| `NavigationStopped` | A move was abandoned. |

```csharp
using ReactiveUI.Primitives;

IDisposable subscription = frame.ObserveNavigated()
    .Subscribe(e => Title = e.Uri?.ToString() ?? "Home");

subscription.Dispose();
```

## Get a result back from a page

A `PageFunction<T>` is a page that returns a value of type `T`, like a dialog inside the frame. It is rarely used today. For new code, open a [dialog](windows.md#open-a-dialog), or keep the answer in a view model.

```xml
<PageFunction x:Class="HelloApp.Pages.NamePage"
              x:TypeArguments="sys:String"
              xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
              xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
              xmlns:sys="clr-namespace:System;assembly=mscorlib">
    <StackPanel>
        <TextBox x:Name="NameBox" />
        <Button Content="Done" Click="OnDone" />
    </StackPanel>
</PageFunction>
```

```csharp
public partial class NamePage : PageFunction<string>
{
    public NamePage() => InitializeComponent();

    private void OnDone(object sender, RoutedEventArgs e) =>
        OnReturn(new ReturnEventArgs<string>(NameBox.Text));
}
```

The caller listens for `Return`:

```csharp
var page = new NamePage();
page.Return += (_, e) => Title = e.Result;
NavigationService?.Navigate(page);
```

## Go deeper

### How it works

Each `Frame` and `NavigationWindow` has one [`NavigationService`](../reference/presentation-framework-other-namespaces.md). A call to `Navigate` runs these steps.

1. It raises `Navigating`. Canceling raises `NavigationStopped` and returns `false`.
2. A URI that differs only by a `#fragment` moves inside the current page.
3. It loads the content. Local content loads before `Navigate` returns. Web content loads on a background thread.
4. It records the old page in the journal.
5. It shows the content, then raises `Navigated` and `LoadCompleted`.

`Application` raises the same events after the frame, for a `NavigationWindow` only.

| Address | Loads from |
| --- | --- |
| Relative or `pack://application:` | Compiled pages and resources in your assembly, then files beside the app. |
| `pack://siteoforigin:` | Files beside the app. |
| `file:` | The file. |
| `http:` or `https:` | A web request. HTML shows in a `WebBrowser`. |

A journal entry for a page opened by URI stores the address. It keeps the object when `JournalEntry.KeepAlive` is set. A page you passed as an object is always kept.

### Every option

| Member | Default | Effect |
| --- | --- | --- |
| `Frame.JournalOwnership` | `Automatic` | Chooses between its own journal and a parent's. |
| `Frame.NavigationUIVisibility` | `Automatic` | Shows or hides the Back and Forward bar. |
| `Frame.SandboxExternalContent` | `false` | Shows XAML from outside the app in a `WebBrowser`. |
| `NavigationService.StopLoading` | | Cancels a pending web load. |
| `NavigationService.AddBackEntry` | | Adds a journal entry with custom state. |
| `NavigationService.GetNavigationService` | | Finds the service of the nearest frame or window. |

### Exceptions and edge cases

| Exception | When |
| --- | --- |
| `InvalidOperationException` | `GoBack` or `GoForward` has no entry. |
| `InvalidOperationException` | `AddBackEntry` has no content or no state. |
| `InvalidOperationException` | You add a child or text to a `Frame`. |
| `InvalidOperationException` | You use the journal of a frame that shares its parent's journal. |
| `FileNotFoundException` | A local address does not exist. |
| `NotSupportedException` | The address scheme is not supported. |

- A failed load raises `NavigationFailed` first. Set `Handled` to stop the exception.
- `Navigate` returns `false` when you call it from inside another navigation.
- `GetNavigationService` returns `null` outside a frame or navigation window.

### Extend or replace it

- Implement `IProvideCustomContentState` to save and restore state with a journal entry.
- Handle `FragmentNavigation` to scroll to a named part.

### Differences from WPF

- Local content loads before `Navigate` returns, so `Navigated` runs inside that call.
- Loading web pages in a frame needs the web browser feature. See [platforms](../platform/README.md).

### Source

- `src/RPF.PresentationFramework/Navigation/NavigationService.Core.cs`
- `src/RPF.PresentationFramework/Navigation/NavigationService.Loading.cs`
- `src/RPF.PresentationFramework/Navigation/NavigationContentLoader.cs`
- `src/RPF.PresentationFramework/Navigation/NavigationDestination.cs`
- `src/RPF.PresentationFramework/Frame.cs`

## See also

- [Frame and Page controls](../controls/frame-and-page.md)
- [Windows](windows.md)
- [Commands](commands.md)
