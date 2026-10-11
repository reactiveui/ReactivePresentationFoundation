# Base URI compatibility

The `System.Windows.Navigation.BaseUriHelper` public contract is an attached
`BaseUriProperty` field and `GetBaseUri(DependencyObject element)`. WPF does not
supply public attached-property setter or local-value getter methods on this type.
The implementation follows dotnet/wpf commit
`4726a1a94599e1c2aa090f5326e2ca930f016c7d` (WPF 10.0.13).

Lookup checks the object's attached value before its IUriContext value. A nearest
non-null value stops the ancestor search. UI elements search visual UI ancestry
before falling back to logical input ancestry. Content elements use their content
parent association; ordinary visuals use physical parents. Plain dependency objects
stop the search. Relative results resolve against the application base URI; a tree
without a value uses that base URI directly. Null input rejects parameter `element`.
The dependency property has a null default and is not an inherited property.

Pack URI construction uses the maintained .NET System.IO.Packaging 10.0.13 C#
library, preserving `pack://application:,,,/` parsing and relative resolution on
Linux. This section does not implement WPF's preloaded site-of-origin container,
resource request handling, assembly-component resource lookup, or full application
navigation. It supplies the base URI property and lookup needed by the subsequent
presentation XAML loader. Pack URI syntax support alone does not establish resource
retrieval or complete application compatibility.

Declaration comparisons and focused Linux tests are recorded in
a dated validation record, since removed from the tree and kept in Git history. These checks are scoped to this type and its
lookup behavior; they are not a whole-WPF or binary compatibility result.

The UIElement and ContentElement protected-internal virtual GetUIParentCore hooks
are also supplied, with framework overrides returning one logical Parent link.
External subclasses can override the hooks through their protected accessibility.
Base URI logical fallback calls that virtual hook. The separate UIElement3D type
and its input-parent branches are still missing; the current ancestor tests cover
the available two-dimensional UI, ordinary visual and content elements.
