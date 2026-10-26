# Descriptor312: attached attributes and special-method controls

The native comparison reproduced three attached-descriptor mismatches:
AttributeProviderAttribute was retained but its referenced attributes were
omitted; conflicting read-only attributes were combined with OR; duplicate
attribute identities remained visible during enumeration.

This C# fix imports attributes from the referenced type or first public named
member, including properties, methods and fields. Empty member names select the
type; missing types/members contribute nothing. Expansion is limited to the
original getter/type attribute list. Normal identities retain the first
attribute, while read-only declarations use the last raw value before applying
dependency-property and missing-setter constraints. Metadata defaults remain
authoritative. The final collection normalizes duplicate TypeId identities.

The provider attribute normally targets properties. The probe and TUnit owners
use a legal C# method-target subclass of AttributeProviderAttribute to exercise
the attached getter route without generated IL or invalid metadata.

## Native oracle

`DescriptorAttributeProbe.cs.txt` runs unchanged against native WPF and RPF.
Both projects use assembly name `Native` so named provider references resolve
identically. Native targets are net10.0-windows/net11.0-windows; RPF targets are
net10.0/net11.0 and import the normal repository dependency-identity repair
target. All 17 observations are identical, with no output normalization.
Raw Windows CRLF SHA-256 before Git normalization:
`33F58B8CB16D5DB643C0E0BA7A894BD2AD16B7BA0E02E4C057D10DF595DBB487`.
The retained pre-fix RPF output demonstrates the mismatches.

Eight attribute observations cover getter/type conflicts and type/member
providers, missing types/members and empty names. Nine special-method
observations cover local-value gating, custom reset, overload selection and
private method rejection. These controls showed existing special-method
behavior already matched native; no speculative overload-priority change was
made. In this owner shape native selects the first derived-parameter overload,
despite the later exact DependencyObject overload.

The implementation reference is
[WPF dependency-object descriptor](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/WindowsBase/MS/Internal/ComponentModel/DependencyObjectPropertyDescriptor.cs).
Scratch projects and raw logs remain under `C:/Temp/rpf-descriptor312-*`.

## Verification

Ten new TUnit cases pass. Full Windows Release results on each of net10.0 and
net11.0: WindowsBase 1,042 passed with zero failed/skipped; Presentation 5,886
passed with the existing symlink privilege failure and expected native Linux
dialog skip; Media 112 passed with zero failed/skipped. All six final module
builds succeeded with zero warnings/errors.

Commands use `dotnet build tests/<project>/<project>.csproj -c Release -f <tfm>`
then the TUnit assembly with `--coverage --coverage-output-format cobertura
--report-trx --results-directory <directory>`. MTP MCP inspected descriptor
coverage against
`C:/Temp/rpf-descriptor312-final-WindowsBase-net10.0/4c81d22b-4dc2-4cda-8f8f-6449c41286e8.cobertura.xml`.
The new attribute branches are covered; custom-provider, editor, ignored-type
and several guard paths remain missed/partial. No full-coverage claim is made.

## Remaining acceptance

Custom TypeDescriptionProvider identity/delegation and reflection-type remapping,
multiple/nonrecursive providers and custom TypeId/order behavior, descriptor
special-method caching under provider refresh, exception/reentry/lifetime
behavior, editor/child descriptors, hidden CLR and ignorePropertyType controls
still need stronger evidence. The existing parity inventories remain stale.
Descriptor public declarations match the prior 49-member native cohort; this
increment changes no public declarations and does not certify all behavior.

ActualWidthProperty, IsMouseOver and public DependencyPropertyHelper APIs remain
missing. Captured metadata, full change-argument flags/equality, template
membership/dynamic kinds, allocation measurements, detached text containers,
broader API/rendering/serialization, Linux and Native AOT remain queued. The
durable item and overall goal remain partial.
