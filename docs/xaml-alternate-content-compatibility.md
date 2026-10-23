# XAML AlternateContent compatibility

RPF's `System.Xaml.XamlXmlReader` implements the AlternateContent, Choice and
Fallback rules from dotnet/wpf commit
`4726a1a94599e1c2aa090f5326e2ca930f016c7d` (`XmlCompatibilityReader`).

The first Choice whose Requires prefixes all resolve to supported namespaces is
selected. If none is selected, the optional Fallback is exposed. Empty selected
choices still prevent fallback selection. Unselected subtrees are skipped without
interpreting their compatibility markup.

The reader validates required Choice elements, branch ordering, duplicate
fallbacks, exposed branch attributes and direct-child structure. Requires uses
WPF's literal-space grammar and stops resolving prefixes at the first unsupported
namespace. Later choices still require a nonempty Requires attribute after a
selection, but their prefix lists are not resolved.

WPF's less obvious behaviors are preserved: namespace declarations on Choice or
Fallback count as exposed attributes; compatibility attributes are processed in
source order, with Ignorable rechecking preceding attributes; transparent
ProcessContent wrappers delegate branch state. A local
Ignorable, ProcessContent or Preserve directive creates a compatibility scope that
can mask enclosing AlternateContent state for ordinary elements, whereas
MustUnderstand does not. Structural errors retain the physical element location;
missing choices on nonempty blocks are reported at the closing tag.

`SkipXmlCompatibilityProcessing` exposes the compatibility markup as ordinary
XAML nodes. This section does not establish complete WPF parity: namespace
substitution is covered in [its own section](xaml-namespace-mapping-compatibility.md).
[Whitespace through hidden wrappers](xaml-compatibility-whitespace.md) is also
covered separately, as is [attribute text normalization](xaml-attribute-text-compatibility.md).
Public WPF loader integration and BAML still require further work.

Focused tests are in `XamlAlternateContentTests`; validation receipts are stored
under `docs/compatibility-receipts/xaml-alternate30/`.
