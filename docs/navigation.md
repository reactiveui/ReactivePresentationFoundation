# Navigation to pages by URI

Ported from WPF `NavigationService.cs`, `MimeObjectFactory.cs`, `AppModelKnownContentFactory.cs`, `BindUriHelper.cs` and `Application.cs` (`StartupUri`, `LoadComponent`). The journal and custom content state are described in [navigation-custom-content-state.md](navigation-custom-content-state.md), fragments and fixed documents in [fixed-page-navigation.md](fixed-page-navigation.md).

## Compiled roots

The RPF XAML compiler adds, to the generated `InitializeComponent` of the application (the code that already calls `RegisterPage`), a call of `RPF.Presentation.CompiledRoots.Register` for every XAML file whose root has an `x:Class` (`Page`, `UserControl`, `Window`, `FlowDocument`, a `ResourceDictionary` with a class, and any other root), but not for the `Application`. A registration is the assembly name, the resource path of the XAML file, a factory that creates the root and calls `InitializeComponent`, and an initializer that fills an existing instance. Nothing uses reflection, so the registry works in a Native AOT application.

`CompiledRoots` is an RPF extension (the public registration entry point; the lookup is internal). A path is found as `Pages/Start.xaml`, `/Pages/Start.xaml`, `pack://application:,,,/Pages/Start.xaml` or `/Assembly;component/Pages/Start.xaml`; names compare without regard to case and a `.baml` extension counts as `.xaml`. There is no module initializer: registration happens when the application initializes, so assemblies that resolve the framework late in `Main` are not affected. A referenced library registers its roots by calling `CompiledRoots.Register` itself.

A compiled root needs a public parameterless constructor, as in WPF, where the loader creates the root through its default constructor. The generated factory is `new Root()` followed by `InitializeComponent()`, which the generated code runs only once per instance.

* `Application.LoadComponent(Uri)` creates the root of a relative resource URI and throws `ArgumentException` for an absolute URI, as WPF does. It looks for, in this order: a compiled root, an embedded `.baml` in the `.g.resources` of the assembly (read through `PresentationRuntime.ComponentLoader` when it is an `ICompiledRootLoader`, as `RPF.Baml.BamlComponentLoader` is), an embedded resource, a content file beside the application.
* `Application.LoadComponent(object, Uri)` runs the registered initializer, otherwise the `ICompiledComponentLoader`.
* `Application.StartupUri` accepts any of these. A `Window` is shown; any other root, for example a `Page`, is presented by a new `NavigationWindow`, as in WPF; an `http` or `https` address makes a `NavigationWindow` navigate to it. A window registered with `RegisterPage` is still found first.

## Navigation by URI

`Frame.Source`, `Frame.Navigate`, `NavigationWindow.Source`, `NavigationService.Navigate`, `Hyperlink.NavigateUri` and `RequestNavigate` resolve a relative URI against the `BaseUri` of the navigator, or the application base `pack://application:,,,/`, and read the destination by its kind:

| URI | Source |
| --- | --- |
| `pack://application:,,,/[Assembly;component/]Path` or relative | compiled root, embedded compiled XAML, embedded resource, then a content file beside the application |
| `pack://siteoforigin:,,,/Path` | a file beside the application (`AppContext.BaseDirectory`; `Application.GetRemoteStream` reads the same place) |
| `file:` | the file |
| `http:`, `https:` | an HTTP request, answered asynchronously |

The content type decides what is made of the stream, as `MimeObjectFactory` does: `application/xaml+xml` (and the XPS fixed document, sequence, page and dictionary types) is parsed with `XamlReader`; `application/baml+xml` (a `.baml` file or resource) is created through the registered `ICompiledRootLoader`; `text/html` and `text/htm` are shown in a `WebBrowser`; anything else fails with `InvalidOperationException` through `NavigationFailed`. For files the extension gives the content type (`.xaml`, `.baml`, `.htm`, `.html`).

The URI that `Navigating`, `Navigated`, `Source`, `CurrentSource` and `JournalEntry.Source` show is the one WPF shows: relative to the application base for application URIs, absolute otherwise. `JournalEntry` also keeps the absolute URI, so going back resolves it again independent of the base of the navigator.

Events: `Navigating` (with `WebRequest` for web destinations), `NavigationProgress` (once, with the size of the content), `Navigated` and `LoadCompleted` (with the `WebResponse` that delivered the content, which is closed after `LoadCompleted`), `NavigationFailed` (with the request, the response of a `WebException` and the exception; an unhandled failure is thrown), `NavigationStopped`. Local destinations complete before `Navigate` returns, as WPF's pack requests do. A web destination returns `true` from `Navigate` and completes on the dispatcher of the navigator: `StopLoading` or a newer navigation aborts the request and raises `NavigationStopped`; a response that arrives later is dropped.

A fragment (`Page.xaml#section`) navigates to the page, then raises `FragmentNavigation`. A fragment of the content that is presented raises `FragmentNavigation`, records a journal entry when a handler handled it, and raises `Navigated` and `LoadCompleted`. A fragment-only URI (`#section`) does the same.

## Journal

An entry that was loaded from a URI keeps no content unless `JournalEntry.KeepAlive` is set on it: going back or forward creates the page again from its URI (a new instance from the compiled root factory). Content that was set with `Navigate(object)` or `Content` has no source and is kept by reference. `Refresh` loads the URI again.

### Entry names

`JournalEntry.Name`, which the back and forward drop-downs of `NavigationWindow` and `Frame` show, is taken in the order of WPF `NavigationService.CreateEntry`: the `JournalEntryName` of the custom content state; the attached `JournalEntry.Name` of the content; the `Title` of a `Page`; and for the last two the fragment of the address is appended (`Home page#section`). When none of them gives a name, the top-level `NavigationWindow` uses its own `Title`, followed by the address in parentheses when the content has one (`Shell (Pages/Plain.xaml)`); any other navigator uses the address, and content with no address is named "Untitled" (the string of the WPF resources, translated in the same languages). The address is shown as `JournalEntry.GetDisplayName` does: a relative address as it is, an application resource by its path (the part after `;component/` for a resource of another assembly), a file of the site of origin by the address of the file beside the application, any other address as it is. The name is made when the entry is created, so a title that changes later does not rename an entry.

`JournalEntry.KeepAlive` keeps the content instance of an entry that was loaded from a URI, so going back returns the same page.

## Web content and `SandboxExternalContent`

`http` and `https` documents are fetched with the same request helper as XPS sources over HTTP (default user agent, application cookies, stored response cookies). HTML is handed to a `WebBrowser` that navigates to the address, so `PresentationRuntime.BrowserBackendFactory` must be configured. When `sandboxExternalContent` is true (`Frame.SandboxExternalContent`), XAML from any destination other than `pack://application` is shown in a `WebBrowser` instead of being parsed, as in WPF. RPF has no partial trust, so that is the only effect of the flag; the content is not otherwise restricted.

## Not implemented

* `PackWebRequest` and `PackWebResponse` of application resources: `NavigatingCancelEventArgs.WebRequest` is null for local destinations, `NavigationEventArgs.WebResponse` for compiled roots.
* HTML inside the application resources (nothing can serve it to a browser), and delegating unknown content types to the default web browser.
* Incremental `NavigationProgress` events, asynchronous XAML parsing (`XamlReader.LoadAsync`) and the `NavigateInfo` journal state of WPF (`RootViewerState`, restoring control state).
* The compiler cannot register a root whose class has no public parameterless constructor, and does not emit a `PageFunction<T>` root (`x:TypeArguments`).

Verified on Linux. Not verified on Windows or macOS.
