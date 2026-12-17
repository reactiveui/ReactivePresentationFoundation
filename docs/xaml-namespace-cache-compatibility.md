# Shared XML namespace cache

XamlTypeMapper now shares implicit XML namespace discovery across mapper instances,
matching the runtime XmlnsCache source in dotnet/wpf commit
`4726a1a94599e1c2aa090f5326e2ca930f016c7d`.

The first regular lookup for a URI snapshots the currently loaded assemblies,
collects matching XmlnsDefinition attributes in order and caches even an empty
result. A later-loaded assembly cannot change that URI's result in a fresh mapper.
An uncached URI sees the newer assembly snapshot. Explicit maps and processing
instructions remain mapper-specific and retain their precedence.

Definition mappings use their containing assembly identity, including when an
attribute supplies an optional AssemblyName. Empty XML or CLR namespace arguments
throw. Compatibility attributes are processed over the same snapshot after the
mapping result has been cached; repeated identical old-to-new pairs are accepted,
conflicting pairs throw. A failed compatibility scan consequently leaves the URI
mapping cached, as in WPF. The compatibility map is internal groundwork for the
reader and does not yet establish complete markup-compatibility processing.

The BAML URI-to-assembly registration branch and complete WPF reader remain
outside this section. Public API additions are unchanged by this internal cache.

A C# Reflection.Emit regression loads a namespace-defining assembly after an
initial miss, verifies the miss stays shared, resolves a different fresh URI from
the same assembly, and verifies compatibility-attribute discovery. Validation is
recorded in a dated validation record, since removed from the tree and kept in Git history.
