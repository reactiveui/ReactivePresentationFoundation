# XmlNamespaceMappingCollection

`System.Windows.Data.XmlNamespaceMappingCollection` is a managed collection of visible XML namespace mappings. It derives from `XmlNamespaceManager`, uses a private `NameTable`, and implements `ICollection<XmlNamespaceMapping>` and the internal `IAddChildInternal` marker. The parameterless constructor starts with the manager's built-in bindings; enumeration omits the reserved `xml` and `xmlns` bindings and returns the remaining visible bindings as `XmlNamespaceMapping` values.

`Add`, `Contains` and `Remove` require a non-null mapping with a non-null URI. `Add` adds or replaces the binding for its prefix using `Uri.OriginalString`; `Contains` compares that same string with the currently resolved URI, and `Remove` removes the matching binding from the current scope. `Count`, `Clear` and `CopyTo` traverse the public virtual nongeneric enumerator. The generic interface enumerator and protected `ProtectedGetEnumerator` instead use the collection's base enumeration path. This distinction is observable when a subclass overrides public `GetEnumerator`. `Clear` removes each yielded mapping through `Remove`.

The focused parity evidence compares the genuine managed reference oracle with the candidate for the runnable collection corpus and inheritance behavior. It also compares the full public/protected declaration metadata, including constructor-aware signatures, parameter names, member flags and nullable metadata. The internal marker's ownership and metadata are checked separately. See the [validation record](../validation/COHORTS.md) for the accepted run, its scope, and retained artifacts.

This evidence covers the managed collection contract for the frozen assemblies. It does not establish XAML parser integration or Windows native behavior.
