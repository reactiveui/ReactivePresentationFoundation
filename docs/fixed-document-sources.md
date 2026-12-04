# Fixed document sources

`DocumentReference.Source` and `PageContent.Source` name the document or page that a `FixedDocumentSequence` or `FixedDocument` loads on demand. This page lists the sources that load, how they load, and what differs from WPF 11.0.0.

## Sources that load

| Source | Loader | Notes |
| --- | --- | --- |
| A part of a package that is stored in `PackageStore` (`pack://package:...`) | The XPS validating loader | Content type, relationships, root namespace, URI references and encoding are checked as `XpsValidatingLoader` checks them. A part that does not exist fails with `InvalidOperationException`, as the cached package of WPF does. |
| A resource of the application (`pack://application:,,,/Assembly;component/Path.xaml`) | The compiled-markup loader or the loose XAML loader | See below. |
| A file (`file:` URI) | The loose XAML loader, or the compiled-markup loader for a `.baml` file | The file path is opened directly. WPF 11.0.0 has no filesystem link cycle detection, so RPF has none either. |
| An HTTP or HTTPS address | The loose XAML loader, or the compiled-markup loader | See "Web sources". |

Every source other than a package part is loaded with the restrictive XAML reader of WPF: only the primitive types, the types of `System.Windows` that derive from `DependencyObject`, the document structure types, `ResourceDictionary`, `StaticResourceExtension` and `LinkTarget` are created, and the XAML directives other than `x:Key`, `x:Name`, `x:Items` and positional parameters are dropped. `MediaElement` and `WebBrowser` are blocked unless the application opts out with `Switch.System.Windows.Markup.OptOutOfNavigationTypeRestrictiveXamlBlock`.

A source that names another package, a file or an address from inside a package fails with `FileFormatException` before any request is made.

## Application resources

The source is resolved as WPF resolves it:

- The first segment of the path may name the assembly (`Assembly;component/`, with an optional version and public key token). Without it the entry assembly (`Application.ResourceAssembly`) is used.
- The resource is looked up, in lower case, in the generated resource set `Assembly.g` of the assembly. A request for `Page.xaml` finds the compiled form `page.baml` first and the loose `page.xaml` second. A request for a `.baml` name fails with `IOException`, and so does a name that is not in the resource set.
- The content type comes from the extension: `.baml` is `application/baml+xml`, `.xaml` is `application/xaml+xml`, anything else is `application/octet-stream`, which no loader accepts (`ApplicationException`, with the message of the caller).
- Compiled markup loads through the root loader that is installed in `PresentationRuntime.ComponentLoader`. The root loader is an RPF extension (`RPF.Presentation.ICompiledRootLoader`); `RPF.Baml.BamlComponentLoader` implements it. The root is created from the first element of the markup, the types of local namespaces are looked up in the resource assembly, and the root receives the pack URI as its base URI. Without a root loader a compiled resource fails with `NotSupportedException`.
- Glyph fonts and images that the loaded page names with relative URIs resolve against the base URI of the page, through the application resource support of the font and image loaders.

### Native AOT

The BAML reader creates the root and every element with `Activator.CreateInstance`, and looks types up by name in the assemblies that hold the markup. An application that loads compiled pages keeps the root type of each page and the types that its markup names (for example with `DynamicDependency` attributes or a trimmer root descriptor for the resource assembly), and installs `new BamlComponentLoader()` in `PresentationRuntime.ComponentLoader` at startup. Loose XAML loads through the type registrations of the XAML schema context as before.

## Web sources

The request is made with `HttpWebRequest`, as WPF does, so that a failure reports an `HttpWebResponse`.

- User agent: a request without one carries `DefaultUserAgent`. On Windows it is the string of the URL moniker (`ObtainUserAgentString`), as in WPF; elsewhere `Mozilla/4.0 (compatible; MSIE 8.0; RPF)`.
- Cookies: on Windows the cookies of WinINet (`InternetGetCookieEx`, `InternetSetCookieEx` with P3P evaluation) are sent and stored, as in WPF. Elsewhere a managed cookie container is shared by every web request of the framework (`Application.GetCookie`, `Application.SetCookie`, `DocumentReference`, `PageContent`, `BitmapImage`, `LateBoundBitmapDecoder`).
- Credentials: WPF sends the default network credentials to hosts of the local machine, intranet and trusted zones. On Windows RPF asks `IInternetSecurityManager.MapUrlToZone` for the zone, after the checks for literal and resolved private addresses that WPF also does first. Off Windows no request sends them. The `Switch.System.Windows.Net.DoNotApplyZoneCheckForDefaultCredentials` AppContext switch sends them to every host, as in WPF. The Windows calls are compiled but not run here (open).
- Redirects are followed by `HttpWebRequest`; the loaded root keeps the requested URI as its base URI, and a missing or generic content type (`text/plain`, `application/octet-stream`) falls back to the extension of the final response URI (`.xaml`; `.baml` only for a missing type).
- Compiled markup (`application/baml+xml`) loads through the root loader.
- The asynchronous request of `PageContent` (`GetPageRootAsync`, `GetPageRootAsyncCancel`, `GetPageRootCompleted`) runs the same load on the dispatcher. A cancelled request completes with `Cancelled` set and no result; a request that fails with `ApplicationException` or `FileFormatException` completes with that error; other exceptions are not caught, as in WPF.

## Failures

| Situation | Result |
| --- | --- |
| The stream cannot be opened | The exception of the transport (`IOException`, `WebException`, `InvalidOperationException` for a missing package part) |
| The content type is not handled | `ApplicationException` ("unrecognized type of document stream" or "page stream") |
| A page source loads something other than a `FixedPage` | `ApplicationException` |
| A document source loads something other than a `FixedDocument` | `NullReferenceException`, as `DocumentReference` dereferences the cast result |
| The page is already the child of another parent | `InvalidOperationException` from the logical tree |
| Disposing the stream throws | The exception propagates |

WPF 10.0.13 returned null from the page loader for a `NullReferenceException` of the restrictive reader unless the navigation-type switch above was set. The WPF 11.0.0 sources have neither that handler nor the switch in `RestrictiveXamlXmlReader`; RPF keeps the 10.0.13 behavior until it is compared on Windows.

## Sequences from packages

`XpsDocument.GetFixedDocumentSequence()` loads the starting part of a package that was opened by path (or registered in `PackageStore`) with the restrictive reader. Its `DocumentReference` and `PageContent` children load their parts through the validating loader when the sequence is initialized (documents and the first pages) or when a page is requested. `FixedDocumentSequence.DocumentPaginator` pages across the documents, appending a reference reports the global page range through `PagesChanged` and `PaginationProgress`, a reference without a document fails with `ApplicationException`, and `PrintTicket` is the attached property of WPF.

Verified on Linux. Not verified on Windows or macOS.
