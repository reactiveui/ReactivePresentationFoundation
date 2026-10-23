# WPF XAML reader entry point

`System.Windows.Markup.XamlReader.Load(System.Xaml.XamlReader)` consumes a XAML node reader through the WPF loader. Pass a reader created with `System.Windows.Markup.XamlReader.GetWpfSchemaContext()` when WPF type metadata and WPF node handling are required. The returned object is the root created by the object writer.

The WPF schema context is shared across calls. Load failures follow the WPF parse exception behavior, including source line information and a reader-provided base URI when available. The overload rejects a null reader with `ArgumentNullException`.

This section follows dotnet/wpf commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`.
The caller retains ownership of the node reader. The successful loading path uses
a default parser context, so the reader's URI is used for diagnostics and does
not stamp the root dependency object's base URI. An application root receives
the default application markup base URI. Application class initialization runs
before object loading, as in WPF.

An existing presentation parse exception can acquire the reader's diagnostic
URI. WPF's outer generic-exception wrapping path receives no line-information
provider and can discard the inner loader's coordinates and URI, including a
malformed Freeze value. That source behavior is retained rather than improved.
Critical exceptions propagate unchanged.

The method-shaped schema accessor and instantiable reader class retain WPF's
public API through narrowly targeted analyzer suppressions. The non-boolean
synchronous XML/string/stream `Parse` and `Load` overloads are implemented.
Stream and `XmlReader` inputs close after successful loading and remain open
when parsing fails. A parser context supplies namespace mappings and a base URI;
when its URI is missing, the XML reader URI is used, followed by the application
base URI. The resolved URI is applied to dependency-object roots.

The bool/restrictive reader overloads, asynchronous loading, and BAML loading
remain pending, so this section does not establish full WPF compatibility.

Linux build and focused reader, loader and schema regression receipts for the
node-reader surface are under
`docs/compatibility-receipts/wpf-public-reader34/`. Receipts for synchronous
XML-backed overloads are under
`docs/compatibility-receipts/wpf-sync-reader36/`.
