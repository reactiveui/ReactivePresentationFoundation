# XamlTypeMapper compatibility

The public and protected declarations of `System.Windows.Markup.XamlTypeMapper`
match the WPF 10.0.13 reference assembly in the scoped declaration and nullable
caller checks. Implementation source was compared with dotnet/wpf commit
`4726a1a94599e1c2aa090f5326e2ca930f016c7d`.

The mapper retains caller-owned assembly and namespace arrays, ordered explicit
mappings, processing instructions, positive and negative legacy lookup caches,
and the two-pass known-type-before-reflection search. Known types require an
exact CLR namespace and full assembly identity. Internal-type overrides follow
the WPF visibility walk. Registered assembly files load lazily through LoadFile;
path changes do not discard previously resolved legacy types or namespace entries.
XML namespace attribute discovery scans loaded assemblies without loading the
assembly search list. The containing assembly supplies each attribute's identity.

A mapper-aware System.Xaml schema context supports live processing instructions,
explicit namespace maps, visibility policy and registered assembly paths. This
provides actual parser resolution rather than aliasing a different XamlReader API.
Allowed internal types now use the pinned source's plain visibility-masking
descriptor, with both allowed and denied descriptors cached per mapper. Ordinary
readers apply local/friend assembly checks before accepting a non-public type;
see [the visibility note](xaml-type-visibility-compatibility.md) for scope and receipts.

Scope: declaration matching is not complete runtime or binary compatibility.
The legacy BAML serializer/member tables and BAML-driven namespace-cache population
are not implemented here. XML namespace cache state is shared across mapper instances rather
than recomputed after each new mapper. Only known types present in RPF can resolve.
The complete WPF XamlReader, restrictive reader and asynchronous dispatcher loader
remain separate work. SDK/settings-only migration and prebuilt-library compatibility
are not established by these scoped checks.

Validation receipts are in a dated validation record, since removed from the tree and kept in Git history. Strict net10.0
builds and focused Linux tests cover explicit mappings, stale misses, known-type
precedence, visibility, lazy paths and schema resolution.
