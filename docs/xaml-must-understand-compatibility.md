# XAML MustUnderstand compatibility

The XML reader validates `mc:MustUnderstand` using the namespace support rules
in [the pinned WPF compatibility reader](https://github.com/dotnet/wpf/blob/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/Shared/System/Windows/Markup/XmlCompatibilityReader.cs)
and [its System.Xaml namespace callback](https://github.com/dotnet/wpf/blob/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/System.Xaml/System/Xaml/InfosetObjects/XamlXmlReader.cs).

Every listed prefix must resolve in the current lexical scope, and its namespace
must be supported. An unsupported namespace fails even when also marked
`mc:Ignorable`. Undefined prefixes and unsupported namespaces throw
`XmlException` with physical attribute coordinates, independently of the public
line-info setting. Empty prefix lists are accepted. Compatibility prefix lists
use literal spaces after trimming; character-referenced tabs do not separate
prefixes. The same lexical rule now applies to `mc:Ignorable`.

XML, XMLNS, XML Schema instance, and markup compatibility namespaces are
predefined. The reserved `xmlns` prefix resolves without being added to namespace
enumeration, matching the XML reader on this machine. Other namespaces use the
schema's compatibility lookup. In particular, the XAML language namespace is
resolved through assembly metadata; an empty reference scope or custom schema
override can reject it. The reader no longer bypasses that schema decision.

When `LocalAssembly` is set, CLR namespace URIs with an omitted or explicitly
empty assembly are supported before consulting the schema callback, matching
WPF's local-assembly substitution rule. This support check reuses the existing
CLR URI parser through an internal helper; no public declarations change.
`SkipXmlCompatibilityProcessing` bypasses compatibility validation and leaves
the attribute visible as an ordinary directive.

This section does not establish complete markup compatibility. Complete
alternate-content grammar, namespace substitution, and
other XML-reader details still require separate work. Full WPF API and binary
compatibility remain incomplete.

Preserve-directive validation and compatibility attribute ordering are described
in [the preserve compatibility note](xaml-preserve-directives-compatibility.md).

The [Linux validation receipts](compatibility-receipts/xaml-mustunderstand28/tests.json)
include the new support checks, restricted and overridden schemas, local
assembly omissions, physical error locations, ProcessContent, and surrounding
reader/loader regressions. The strict net10.0 build is retained alongside them.
