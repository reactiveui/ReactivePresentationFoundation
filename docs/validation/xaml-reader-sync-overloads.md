# Synchronous XAML reader overloads

This change adds the non-boolean synchronous XML-backed `XamlReader.Parse` and `XamlReader.Load` overloads for strings, streams, and `XmlReader` input. The implementation follows `PresentationFramework/System/Windows/Markup/XamlReader.cs` from dotnet/wpf commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`.

The parser-context path builds XML reader settings with property-element UID filtering, the context base URI, and line information. It resolves types through the context mapper's schema context when present and otherwise uses the shared WPF schema context. A missing context base URI is filled from `XmlReader.BaseURI`, or from the WPF application base URI when the reader has no URI. The resolved context URI is applied to dependency-object roots, and application roots receive WPF application markup URI behavior.

The stream overload closes its input only after a successful load. The XML-reader overload likewise closes its input only after a successful load. Both inputs remain open when parsing or loading throws. Null strings are delegated to framework APIs, so both string overloads report the parameter name `s`; stream and XML-reader overloads report `stream` and `reader`.

`PublicXamlReaderXmlInputTests.cs` covers default and explicit base URIs, parser-context namespaces, mapper schema-context overrides, UTF-8 text, success/failure input ownership, and null argument parameter names. Linux build and regression receipts are under `docs/compatibility-receipts/wpf-sync-reader36/`.

The bool/restrictive reader overloads, asynchronous loading, and BAML loading remain outside this change. No public `ParserContext` surface was added.
