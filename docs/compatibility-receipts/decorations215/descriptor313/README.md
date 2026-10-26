# Descriptor313: framework identity and provider composition

The prior name/type fallback accepted ordinary custom and synthetic CLR
descriptors as dependency properties. Valid wrappers also called CLR getters
through RPF's unmarked reflection descriptors. Native WPF rejected the false
associations and kept the underlying reads in dependency-property storage.

This C# increment adds the DependencyObject TypeDescriptionProvider boundary,
internal registration marker and component descriptor adapter. Framework
wrappers compose an uncached operational descriptor to avoid property-enumeration
recursion. Their cache uses the original descriptor's reference identity and
the requested runtime type. Descendant registrations are resolved against that
requested type even when the CLR wrapper was declared on an ancestor. Attribute
filters run after dependency metadata is merged. Provider callbacks and metadata
construction remain outside cache locks.

FromProperty(PropertyDescriptor) now accepts certified marker identity instead
of guessing from names. The operational descriptor selects native storage or
composed descriptor behavior explicitly; assembly identity no longer decides
whether operations are custom. Genuine custom wrappers retain their operations,
event support, category, description, display name and other component metadata.

## Native oracle

`DescriptorProviderProbe.cs.txt` runs unchanged against Windows native WPF
net10.0-windows/net11.0-windows and RPF net10.0/net11.0. All nine final rows match
exactly with no normalization. Raw Windows CRLF SHA-256 before Git normalization:
`416AE135CEE6A5A34B218E954900C23138085636EA133CCB157305A2C53BC66B`.
The scratch RPF project imports the normal repository dependency-identity repair
target; no assembly resolver is used.

Controls cover the marked/cached framework descriptor, rejection of forged and
synthetic descriptors, valid wrapper projection without CLR reads, metadata
overrides independent of attributes, descendant shadow registration, provider
installation/refresh and removal. The retained seven-row pre-fix output is the
initial identity/getter comparison; metadata and shadow controls were added
subsequently to the final probe.

Implementation references:
[WPF provider](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/WindowsBase/MS/Internal/ComponentModel/DependencyObjectProvider.cs)
and [WPF descriptor identity](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/WindowsBase/System/ComponentModel/DependencyPropertyDescriptor.cs).
Scratch projects and exact logs remain under `C:/Temp/rpf-descriptor313-*`.

## Verification

Five new TUnit cases pass; the focused descriptor cohort passes ten. Full Windows
Release results on each of net10.0/net11.0: WindowsBase 1,047 passed with zero
failed/skipped; Presentation 5,886 passed with the existing symlink privilege
failure and expected native Linux dialog skip; Media 112 passed with zero
failed/skipped. All six final module builds succeeded with zero warnings/errors.

Commands use `dotnet build tests/<project>/<project>.csproj -c Release -f <tfm>`
then the TUnit assembly with `--coverage --coverage-output-format cobertura
--report-trx --results-directory <directory>`. MTP MCP inspected new provider and
adapter coverage against
`C:/Temp/rpf-descriptor313-final-WindowsBase-net10.0/05626a7a-0633-4b09-adf7-7a503ef3f07c.cobertura.xml`.
The provider has no missed coverage in that report. The adapter retains four
missed property/editor/child-descriptor lines. This is scoped evidence, not
full component-model acceptance.

## Remaining acceptance

Extended instance/attached-property enumeration, reflection-type remapping,
hidden CLR and ignorePropertyType behavior, custom filtering/TypeId/ordering,
special-method caching under provider refresh, editor/child descriptors,
exception/reentry/lifetime behavior and allocation/trim measurements still
need work. Older API inventories remain stale. Public descriptor declarations
remain the prior 49-member contract; full descriptor behavior is not certified.

ActualWidthProperty, IsMouseOver and public DependencyPropertyHelper APIs remain
missing. Captured metadata and full change-argument flags/equality, template
definition membership/dynamic kinds, detached text containers, broader API,
rendering/serialization, Linux and Native AOT remain queued. The durable item
and full goal remain partial.
