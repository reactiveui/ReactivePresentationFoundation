# Extended converter visibility and type-instance guard

This C# increment matches native extended descriptor behavior in two places.
Converters are accepted only when their actual runtime type has IsPublic set.
Publicly nested converters are therefore excluded, regardless of the enclosing
type's visibility. A public top-level converter retains its identity. The parent
is called once; its original exception propagates unchanged. A null parent result
retains native NullReferenceException behavior rather than becoming a null result.

The provider obtains its preceding extended descriptor first, then wraps only
non-null, non-Type instances. A Type instance retains the base descriptor and
does not enter attached discovery. Null still raises the base provider's
ArgumentNullException in this fixture. Foreign unassociated instances retain
InvalidCastException, while a genuine TypeDescriptor association supports a proxy
backed by dependency-object storage.

## Native comparison

The same Program.cs produces **11 exactly matching rows** across native WPF and
RPF on net10/net11. No normalization is applied. Controls include top-level
public/internal converters, publicly nested converters in both public and
internal enclosing types, null and throwing parent results, null/Type/ordinary/
foreign inputs and associated proxy discovery.

Native raw-output SHA256:
`A81F79A01D1810E1AF2A87F8D5AB44AECC8D7CB5F775AB68633E802F0A146ACE`.

The same final compiled probe against the retained descriptor317 WindowsBase
binary produces five differing rows (`rpf-before.txt`). That older binary's SHA256
is `D4CD57EA62A59E54D971333444217128FEF82F4CD4786C65AB4572F43FEE84AE`.

Reproduce by copying Program.cs and the selected project into separate scratch
directories outside this checkout. Use the pinned SDK and matching native
WindowsDesktop runtimes from source305. Native targets are net10.0-windows and
net11.0-windows; RPF targets are net10.0 and net11.0. Adjust the absolute checkout
paths in Rpf.csproj for another workstation.

Primary sources:

- [Native converter filtering](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/WindowsBase/MS/Internal/ComponentModel/APCustomTypeDescriptor.cs)
- [Native provider guard](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/WindowsBase/MS/Internal/ComponentModel/DependencyObjectProvider.cs)

## Repository verification

Seven new TUnit cases cover the above contracts, including original exception
identity and exact parent call counts. MTP reports 100% lines and branches for
GetConverter; the provider source has no missed lines and two partially covered
branches in ordinary property filtering, outside the changed method.

Release module builds and full TUnit runs for each net10.0/net11.0:

| Module | Passed | Failed | Skipped |
| --- | ---: | ---: | ---: |
| WindowsBase | 1071 | 0 | 0 |
| Presentation | 5886 | 1 | 1 |
| Media | 112 | 0 | 0 |

All six builds have zero warnings/errors. Commands match descriptor317. The
Presentation failure remains Windows symbolic-link privilege; the existing
native Linux dialog test remains skipped. Neither test was changed or suppressed.

## Remaining work

The next confirmed native contract is the per-instance component cache:
mutable dependency objects receive a stable Hashtable without local DP entries;
an uncached sealed Freezable receives no new table, while a table allocated before
freezing remains available. This needs a dedicated RPF implementation, lifetime
and frozen/thread controls, and regression validation.

Children315 still awaits the user decision on the native mutable-hash analyzer
exception. Special-method caching/provider refresh, lazy metadata demand,
editor/children and callback exception/reentry/lifetime/allocation/trimming remain.
Full WPF API, Linux and native AOT parity are incomplete.
