# XAML base directive assignment

The generic object writer follows System.Xaml's root-only, single-assignment base
URI rule from dotnet/wpf commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`.
`XamlLanguage.Base` (written as `xml:base` in XML) supplies absolute URI text. A
relative value follows the upstream Uri constructor failure. A second base value
is rejected even if ordinary duplicate-member checking is disabled. A nested base
directive is rejected even if no root base was supplied.

A base directive can precede construction or arrive after the root was created.
Already-created IUriContext instances are updated immediately. During construction,
the URI is assigned after BeginInit and before AfterBeginInit. Noncritical URI
context setter failures are wrapped in XamlObjectWriterException with current line
information; the System.Xaml critical exception categories propagate directly.
SourceBamlUri remains callback fallback data, not a second writer base URI.

This section changes generic writer behavior without adding public API. It does
not complete presentation XamlReader, resource requests, relative resource loading
or BAML. Scoped Linux tests and the strict build are recorded in
a dated validation record, since removed from the tree and kept in Git history.

Clear removes the open object scopes but retains the context base URI, as in WPF.
A reused writer consequently cannot assign another base URI after Clear.
