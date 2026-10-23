# Known template XAML content routing

Canonical source: dotnet/wpf `4726a1a94599e1c2aa090f5326e2ca930f016c7d`,
`WpfGeneratedKnownTypes`, `WpfKnownType.LookupContentProperty`, and the shared
schema context. Known `FrameworkTemplate`, `ControlTemplate` and `DataTemplate`
descriptors use `Template` as their content member although their public CLR
content attribute remains `VisualTree`.

The existing shared schema cache selects the known descriptor by exact CLR type
identity. Member resolution uses the ordinary WPF member pipeline and its real
deferring loader. Namespace lookup and CLR lookup reuse the same descriptor.
Custom derived templates keep their reflected content attribute. Explicit
`Template` and `VisualTree` markup retain their respective deferred and factory
behavior. Factory definitions must be sealed before direct loading.

The prerequisite `FrameworkElement.Tag` is an ordinary object dependency property
with a null framework metadata default and canonical localizability metadata.
All FrameworkElement subclasses inherit the same property identity.

Tests exercise the public XML reader, independent control and data instances,
real namescopes, target types, retained namespace aliases and resource lookup.
Measured execution results are recorded separately after local validation.

Static resource lookup captures the template's ambient dictionary. Dynamic
resource lookup traverses actual owners, whose local resources precede their
template resources. Tests retain the static result while observing dynamic
owner replacement and fallback to template resources after owner removal.
This ordering follows `FrameworkElement.FindResourceInTree`, reached through
`ResourceReferenceExpression` and `StyleHelper`, rather than an assumed common
precedence for both markup extensions.

This is a bounded known-content table, not a complete generated WPF type table.
HierarchicalDataTemplate and ItemsPanelTemplate remain absent. Owner-aware
TemplateContent parsing, definition-time resource processing, named target type
maps, complete trigger conversion/evaluation, BAML, theme integration and binary
compatibility remain open. The generic deferred replay implementation preserves
ambient resource objects rather than importing WPF's optimized parse records.
