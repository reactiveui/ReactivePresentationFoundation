# ParserContext compatibility

`System.Windows.Markup.ParserContext` implements the WPF public constructors,
properties, IUriContext interface, XML conversion method and implicit conversion.
Scoped declaration and nullable caller comparisons use WPF 10.0.13; implementation
source is pinned to dotnet/wpf `4726a1a94599e1c2aa090f5326e2ca930f016c7d`.

Namespace dictionaries are lazy and stable. XML parser contexts copy active
namespace bindings, language, whitespace and base URI. Conversion preserves WPF's
whitespace converter behavior and URI reconstruction, including its failure for
relative URIs. Reserved xmlns entries copied from XmlNamespaceManager also retain
the upstream conversion exception. Language null assignments become empty strings; whitespace null
assignments remain null. Clearing a previously assigned mapper preserves WPF's
NullReferenceException and resulting null property state. Narrow analyzer
suppressions document this observable compatibility behavior.

Internal language, whitespace, target type, freeze and namespace scopes restore
on pop. Mapper transitions bind an actual mapper-aware System.Xaml schema context.
Full WPF BAML tables, deferred stream state, name scopes, service-provider state
and clone machinery are outside this section. Public surface checks do not prove
complete WPF application execution or binary compatibility.

Strict net10.0 Linux validation covers defaults, XML round trips, namespace scopes,
URI failures, whitespace conversion, nested scopes, mapper transitions and public
metadata. Receipts are in a dated validation record, since removed from the tree and kept in Git history.
