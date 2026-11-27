# Data source providers and pack web requests

`DataSourceProvider`, `ObjectDataProvider`, `XmlDataProvider` and the pack web request types follow the dotnet/wpf v11.0.0 sources.

## DataSourceProvider

`InitialLoad`, `Refresh`, nested `DeferRefresh`, `BeginInit`/`EndInit`, `IsInitialLoadEnabled`, `IsRefreshDeferred`, `Dispatcher`, the
`OnQueryFinished` overloads and the `Data` and `Error` notifications match `DataSourceProvider.cs`. A result that is finished on another
thread is marshalled to the dispatcher of the thread that created the provider. The completion callback runs before the `Data`
notification, then `DataChanged` is raised, then `Error` when it changed.

## ObjectDataProvider

- `ObjectType` and `ObjectInstance` exclude each other (`InvalidOperationException`, the message of WPF). Assigning an instance sets
  `ObjectType`; clearing one source allows the other.
- A `DataSourceProvider` assigned to `ObjectInstance` is chained: its `Data` is the instance and each `DataChanged` refreshes.
- The object is created once and kept until `ObjectType` or `ConstructorParameters` change. `ConstructorParameters` is emptied and
  read-only while an instance is assigned.
- `MethodName`, `MethodParameters` and `ConstructorParameters` changes refresh unless the refresh is deferred.
- The method is called with `Type.InvokeMember` and `Public | Instance | Static | InvokeMethod | FlattenHierarchy | OptionalParamBinding`
  with the invariant culture, so the default binder rules apply (optional parameters, numeric widening, inherited static methods).
- `IsAsynchronous` runs the query on the thread pool and publishes on the dispatcher. Failures that WPF treats as known (argument,
  missing method, target, ambiguous match, access, COM) land in `Error`. Any other failure of a synchronous provider is rethrown to
  the caller of `Refresh`, and lands in `Error` for an asynchronous one. Failures are written to the `System.Windows.Data` trace source.
- Reflection is the WPF contract: the queried type and its constructors and methods must be preserved when an application is trimmed.

## XmlDataProvider

- `Source` is resolved against `IUriContext.BaseUri`, or `pack://application:,,,/` when there is none, when the query runs. The
  property keeps the relative value.
- Sources are read through the pack web request factory for `pack` URIs (application and site of origin authorities, registered
  packages) and through the inner request classes below for `file`, `http` and `https`.
- `Document` returns the assigned document at once; `Source` and `Document` replace each other. A failed query clears `Document`.
- Inline XML arrives through the `XmlSerializer` property; a copy is kept for refreshes and is dropped when a source or a document is
  assigned. Inline XML is read on the calling thread; the selection is built on the thread pool when `IsAsynchronous` is set.
- An XPath query that is invalid selects nothing and is written to the trace source. The result collection follows changes of the
  document (`NodeInserted`, `NodeRemoved`, `NodeChanged`).

## Pack web requests

WPF does not register the `pack` prefix with `WebRequest.RegisterPrefix` (the sources contain only comments about it). It creates pack
requests through `PackWebRequestFactory.CreateWebRequest`, and so does RPF.

- `pack://application:,,,/` serves embedded resources of the resource assembly (by name or with the `;component/` marker), then
  content files beside the application. `pack://siteoforigin:,,,/` serves files beside the application.
- Packages registered in `PackageStore` are served from the store; the cache policy applies as in WPF (`CacheIfAvailable`,
  `CacheOnly`, `BypassCache`).
- A package that is neither registered nor preloaded is read through an inner request for the package location (`file`, UNC, `http`,
  `https`), so `GetInnerRequest` returns it and `PackWebResponse.InnerResponse` holds its response. `ftp` is not supported. The part
  stream is buffered when the package stream cannot seek. WPF reads the package progressively; RPF reads it when the response is created.
- A missing part fails in `GetResponse` with a `WebException`; WPF fails when the stream is requested.
- `ContentType` of the request is returned as set; WPF normalizes it.
- The inner request is an RPF `WebRequest`, not an `HttpWebRequest` or a `FileWebRequest`; a cast to those types fails, because
  `WebRequest.Create` is obsolete in .NET. The http one uses one shared `HttpClient`: `Method`, `Headers` and basic `Credentials` are
  sent, `Timeout` and `Abort` cancel the request, an error status is a `WebException` with `ProtocolError` and the response, a
  connection failure is `ConnectFailure`; `Proxy`, `CachePolicy`, `UseDefaultCredentials`, `PreAuthenticate` and `ConnectionGroupName`
  are stored only. The file one reads with `FileStream`; its `ContentType` comes from the file extension and failures are
  `WebException`s that wrap the `IOException`.

Verified on Linux. Not verified on Windows or macOS.
