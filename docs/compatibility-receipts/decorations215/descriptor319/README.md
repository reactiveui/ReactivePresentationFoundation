# Per-instance component cache

This C# increment implements the native provider's per-object GetCache contract.
Mutable dependency objects receive stable, distinct Hashtables. Cache contents
do not become local dependency-property values. A sealed object with no cache
receives null; a cache allocated before sealing remains available, including on
another thread. Freezing does not make the metadata dictionary read-only.

The managed implementation composes a ConditionalWeakTable from dependency-object
keys to cache dictionaries. Ephemeron ownership handles dictionary-to-owner cycles
without a global strong-key map. The dictionaries are allocated on demand and are
not copied by either Freezable clone family. Component refresh preserves the table
and unrelated caller entries. Non-dependency-object instances, including associated
proxies, retain the preceding provider's behavior. The nullable override expresses
the legitimate absence of a cache; no analyzer suppression is needed.

## Native evidence

The same C# probe produces **13 exactly matching rows** across native WPF and RPF
on net10/net11. No normalization is applied. Controls cover mutable identity,
distinct owners, zero local DP entries, cold/warm sealed objects, frozen thread
access, both mutable/frozen clone families, refresh, dictionary mutation after
freezing and null/foreign/Type/proxy inputs.

Native raw-output SHA256:
`1DFA95E50CE7056D15ECC70CCBFEEC9BB436FDD0196F402131EDC067702349B7`.

The same final probe against the retained descriptor318 WindowsBase binary yields
seven differing rows (`rpf-before.txt`). That older binary's SHA256 is
`2659871A730F995AC77467418BC63EE3B5C8AF9A1866D34C716C052DA7AF9651`.
The probe explicitly reports missing caches instead of allowing null identity
comparisons to disguise their absence.

Reproduce by copying Program.cs and the selected project into separate scratch
directories outside this checkout. Use the pinned SDK and matching native
WindowsDesktop runtimes from source305. Native targets are net10.0-windows and
net11.0-windows; RPF targets are net10.0 and net11.0. Adjust the absolute paths in
Rpf.csproj for another checkout.

Primary reference: [native GetCache and its per-object slot](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/WindowsBase/MS/Internal/ComponentModel/DependencyObjectProvider.cs).

## Repository verification

Seven new TUnit cases cover the native matrix, actual cache contents, owner
backreferences, both clone families and frozen thread access. MTP finds no missed
coverage in DependencyObjectProvider.InstanceCache.cs in the final net10 full
WindowsBase report. Lifetime ownership was reviewed structurally; no forced-GC
test, collection timing guarantee or allocation benchmark is claimed.

Release builds and full TUnit runs for each net10.0/net11.0:

| Module | Passed | Failed | Skipped |
| --- | ---: | ---: | ---: |
| WindowsBase | 1078 | 0 | 0 |
| Presentation | 5886 | 1 | 1 |
| Media | 112 | 0 | 0 |

All six builds have zero warnings/errors. Commands match descriptor318. The
Presentation failure remains Windows symbolic-link privilege; the native Linux
dialog test remains skipped. Neither test was changed or suppressed.

## Remaining work

The user has now authorized the narrowly documented SST1482 override required by
children315's native mutable-hash behavior. Restore and validate that attribute
and its tests next; the earlier pending decision is resolved. Full component
parity still needs special-method caching/provider refresh, lazy metadata demand,
editor/children, callback exception/reentry/lifetime/allocation/trimming controls.
Full WPF API, Linux and native AOT parity remain incomplete.
