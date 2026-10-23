# XAML compatible namespace substitution

RPF's XML XAML reader follows the namespace mapping behavior in dotnet/wpf
commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`, particularly
`XmlCompatibilityReader` and `XamlXmlReader.IsXmlNamespaceSupported`.

Compatible namespace URIs affect element and attribute type/member resolution,
namespace declarations, and prefix lookup. Mapping follows chains returned by the
schema context and rejects cycles. Both successful and unsupported lookups are
cached for the reader; unsupported namespaces retain their original URI.
The four predefined XML, XMLNS, XML Schema instance, and markup compatibility
namespaces retain their identity. The XAML language namespace is resolved through
the schema context rather than treated as unconditionally supported.

With LocalAssembly, CLR namespace URIs that omit an assembly or specify an empty
assembly name are qualified with its full identity. Disabling XML compatibility
processing bypasses compatibility mapping.

The compatibility attribute scan also follows WPF's Ignorable backtracking:
declaring an ignorable namespace rechecks preceding attributes using their raw
namespace URIs. This matters when validating the exposed attribute count on
Choice and Fallback.

Focused C# tests are in `XamlNamespaceMappingTests`. Linux build and test receipts
are stored under `docs/compatibility-receipts/xaml-namespacemapping31/`.
These checks cover namespace substitution, not complete WPF API or binary parity.
