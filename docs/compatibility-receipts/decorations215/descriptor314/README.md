# Attached component discovery and property filters

This C# increment adds the instance extended component descriptor and the native
`PropertyFilterAttribute` consumer protocol. Default discovery selects valid or
locally assigned properties. Extended categories combine by union; equal-default
and explicit-null local assignments count as set. Hidden registrations without a
public owner property or attached getter remain absent. A foreign direct property
appears in the attached view only when the selected local-state category admits it.

Attachment policies intersect attribute groups, union explicit type predicates,
and synthesize the getter parameter constraint when other browsability attributes
exist without an explicit type predicate. Application predicates execute outside
framework cache locks. Descriptor identities and immutable registration snapshots
are cached; successful registration invalidates the inventory immediately.

Ordinary component filters retain native serialization semantics, including the
native `ArgumentNullException` for an uncombined UnsetValues query on this mixed
CLR/DP fixture. Metadata attribute filtering remains in the outer component-model
pipeline. Attached local-state checks do not project values or call virtual
serialization callbacks.

## Binary comparison

`Program.cs` is identical for native WPF and RPF. Build `Native.csproj` with WPF
for net10.0-windows/net11.0-windows, and `Rpf.csproj` against the current checkout
for net10.0/net11.0. The retained RPF project uses this workstation's absolute
checkout path; adjust it for another checkout. Use the pinned SDK/runtime setup
from source305. Native .NET 10 uses the installed Microsoft WindowsDesktop runtime;
native .NET 11 uses the isolated runtime.

All **71 rows** match exactly across both native and both RPF targets. No output
normalization is applied. The probe sorts only its own named fixture properties,
excluding unrelated framework registrations. `rpf-before.txt` retains the missing
enumeration and filtering behavior before this implementation. Native output
SHA256: `B88C76DBBD3AA54BAD6E406EC3FC04391A711980000B179247B668AE54593F70`.

Controls cover initial/set/cleared states, ten filter combinations, direct and
extended views, type-only queries, explicit null/default assignments, hidden and
foreign direct registrations, attribute/type intersection, type unions, and
registration after an inventory has already been read.

Primary implementation references:

- [Native attached descriptor](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/WindowsBase/MS/Internal/ComponentModel/APCustomTypeDescriptor.cs)
- [Native ordinary descriptor](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/WindowsBase/MS/Internal/ComponentModel/DPCustomTypeDescriptor.cs)
- [Native attachment policy](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/WindowsBase/MS/Internal/ComponentModel/AttachInfo.cs)

## Repository validation (Windows, 2026-10-26)

Release builds and full TUnit execution, separately for net10.0 and net11.0:

| Module | Passed | Failed | Skipped |
| --- | ---: | ---: | ---: |
| WindowsBase | 1058 | 0 | 0 |
| Presentation | 5886 | 1 | 1 |
| Media | 112 | 0 | 0 |

All six module builds have zero warnings/errors. Eleven new TUnit cases retain
default/null local ownership, hidden registration exclusion, seven filter states,
ordinary unset failure, type-only SetValues, union/implicit attachment predicates,
and late registration with storage reads bypassing the CLR getter. The existing
inherited-current native regression remains unchanged and passes in the full suite.

Commands for each module and target:

```text
dotnet build tests/RPF.<Module>.Tests/RPF.<Module>.Tests.csproj -c Release -f <TFM> --nologo
dotnet tests/RPF.<Module>.Tests/bin/Release/<TFM>/RPF.<Module>.Tests.dll --coverage --coverage-output-format cobertura --results-directory <results> --report-trx
```

MTP inspected the final WindowsBase Cobertura report: the attachment policy has
one missed line (the no-union-match return), and the extended descriptor has nine
missed parent-forwarding lines. This is not a complete coverage claim. The sole
Presentation failure remains `FileDialogTests.SymbolicLinksRespectDereferenceOption`:
the process cannot create Windows symbolic links without the required privilege.
The existing native Linux dialog test is skipped. Neither test was modified or
suppressed; the user environment-choice question remains pending.

## Remaining parity

This cohort does not establish complete component-model or WPF parity. Reflection
type remapping, hidden-wrapper and ignore-property-type controls, special-method
cache/refresh, editor/child descriptors, callback lifetime/reentry/allocation and
trimming controls remain. AttachedPropertyBrowsableForChildrenAttribute is absent
and requires its own framework implementation and native tree controls. Public
read-only physical properties and dependency-property source helpers remain
separate queued work. Linux and native AOT are not certified by this Windows run.
