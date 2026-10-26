# Descriptor311: dependency-property component descriptors

This C# increment adds System.ComponentModel.DependencyPropertyDescriptor and
all 49 declared public members reported by native WPF reflection, including
canonical parameter names and Public/Sealed/BeforeFieldInit type flags. It
composes dependency-property storage with CLR component descriptors, retaining
native direct/attached names, metadata, read-only reporting, defaults and CLR
attributes. Native operations bypass ordinary CLR wrappers; custom component
descriptors receive delegated operations. Value-change subscriptions, reset and
serialization, cache invalidation, and shared designer coercion are integrated.
Metadata-provider callbacks run outside the shared descriptor cache lock.

DependencyProperty stores the designer callback internally. Ordinary metadata
coercion runs first; designer coercion receives that result. Each stage retains
its own contribution to the coercion flag, including when designer coercion
restores the original raw value. Metadata registration invalidates descriptor
caches after releasing registry/metadata locks.

## Native and RPF observations

`NativeDescriptorProbe.cs.txt` runs against native Windows WPF net10.0-windows
and net11.0-windows. Both raw outputs are byte-identical before Git newline
normalization. Raw CRLF SHA-256:
`2BD44C43DE2B835B440C0475D468DC0A8CCA83936255D59602CD05357138BDC1`.

`RpfDescriptorProbe.cs.txt` runs the same observations against RPF net10.0 and
net11.0. Both match native after removing only the native-only
`;coerced=True` field on `designer-restored-base`. That flag is independently
asserted through RPF's internal source snapshot in the TUnit designer case;
DependencyPropertyHelper remains absent. All 49 public member observations
match without normalization. Retained outputs distinguish native and RPF.

The scratch RPF project imports the repository's Directory.Build.targets for
the existing project dependency identity repair and removes the SDK WindowsBase
facade reference. No resolver or product loading workaround is used. Scratch
projects, commands and logs remain under `C:/Temp/rpf-descriptor311-*`.

Controls cover direct/derived metadata and cache invalidation, a foreign
read-only attached view, public attached accessors, hidden identities, read-only
properties, CLR-descriptor lookup, ordinary CLR rejection, FromName, identity
and equality, notifications/removal, reset/serialization, wrapper bypass,
designer ordering and removal, null validation order, and an invalid target.
The implementation reference is
[WPF DependencyPropertyDescriptor](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/WindowsBase/System/ComponentModel/DependencyPropertyDescriptor.cs).

## Verification

Windows Release TUnit results on each of net10.0 and net11.0:

- WindowsBase: 1,032 passed, zero failed/skipped.
- Presentation: 5,886 passed, one existing Windows symlink privilege failure,
  one existing native Linux dialog skip.
- Media: 112 passed, zero failed/skipped.

All six final module builds succeeded with zero warnings/errors. Commands use
`dotnet build tests/<project>/<project>.csproj -c Release -f <tfm>` followed by
the TUnit assembly with `--coverage --coverage-output-format cobertura
--report-trx --results-directory <directory>`. Exact logs and reports remain
under `C:/Temp/rpf-descriptor311-final-*`.

Five new TUnit cases cover the main behavioral controls and exact null names.
MTP MCP inspected descriptor coverage from
`C:/Temp/rpf-descriptor311-final-WindowsBase-net10.0/12e68908-c678-4379-baa9-5dd42ca0d6dc.cobertura.xml`.
Custom-provider, special reset/serialization, attributes, ignore-property-type
and several guard branches remain unexercised; no full-coverage claim is made.

## Remaining acceptance

The descriptor's public declaration contract now matches this native cohort.
Full descriptor behavior remains partial: attached AttributeProviderAttribute
expansion, custom metadata-provider recognition/delegation, special methods,
hidden CLR types/ignorePropertyType, editor/child descriptors, event lifetime
and callback ordering need stronger native controls. Reflection/trimming and
Native AOT are not certified. Existing parity CSV/JSON snapshots still describe
the older missing type and require a fresh scoped inventory before broader
parity claims.

ActualWidthProperty and IsMouseOver remain absent, as do both public
DependencyPropertyHelper methods. Captured metadata and full property-change
equality/operation flags, template membership/dynamic kinds, sparse allocation,
detached text containers, deeper serialization/rendering, Linux and broader
WPF API acceptance remain queued. Neither the durable item nor the full goal
is complete.
