# Lazy dependency-property storage

DependencyObject allocates its seven precedence-layer dictionaries, initialized-property identity set and effective Core store when first needed. ReactivePropertyStore similarly creates its value dictionary on its first admitted assignment. Ordinary unwritten construction no longer creates these containers. Assigned values, observations, coercion/invalidation and explicit graph snapshots can allocate; already allocated dictionaries retain their capacity after clearing.

Local assignments, including null, remain distinct from effective values and lower layers. Precedence remains local, parent-template trigger, template, style trigger, template trigger, style, default style, inheritance, then fallback. Local enumeration still captures independent assignment identities through the separately documented [enumeration contract](local-value-enumeration.md).

The owner retains its creating thread before the effective store exists. Subclass read or mutation hooks cannot move first-store ownership to another thread. Frozen reads use the published immutable snapshot; freezing releases existing observer captures without creating an absent store. The established commit-before-observer-failure behavior and subsequent cleanup remain unchanged.

First layer writes and clears use the owner's actual optional dictionary by reference. In particular, a virtual mutation-access hook may populate an absent layer during a clear; the outer clear reads the field afterward, removes its requested property, and retains other assignments. The regression exercises all six nonlocal layers through their real APIs, including reentrant access, coercion, thread authority, frozen graph operations and observer failure. Existing weak-owner, captured-observer collection, mutable-default origin and graph lifetime tests remain part of admission.

## Observed managed allocations

The independent Linux x64 .NET 10.0.12 comparison used the historical d2 managed sources plus the repaired enumeration prerequisite. Later Header, Casing and Application.Current changes are outside this comparison. The complete 33-DLL bundles differed only in Core and WindowsBase; all other DLLs, including the forwarding facade, and the compiled observer were byte-identical. Each source tree's 1103 mapped inputs stayed unchanged.

| Public operation | Eager bytes/operation | Lazy bytes/operation | Bytes saved |
| --- | ---: | ---: | ---: |
| Construct ReactivePropertyStore | 120 | 40 | 80 |
| Construct DependencyObject | 856 | 120 | 736 |
| Construct Visual | 952 | 216 | 736 |
| Construct and make the first local assignment | 1240 | 768 | 472 |
| Read an ordinary unwritten DependencyObject default | 0 | 0 | 0 |
| Clear missing ordinary DependencyObject assignments | 0 | 0 | 0 |
| Enumerate ordinary DependencyObject empty locals | 0 | 0 | 0 |
| Construct retained ProgressBar controls | 2528.00128 | 1792.00128 | 736 |

The first seven rows each aggregate 250000 operations across five fresh processes per side, with five 10000-operation rounds per process. Every round had the same allocation value shown. ProgressBar uses three fresh processes per side, 64 retained warm controls and 100000 actual retained controls per process. Each run allocated 252800128 eager bytes or 179200128 lazy bytes, a difference of 73600000 bytes per 100000 controls. Both include the same 128 measured bytes beyond the per-control multiple. Each Progress process observed one generation-0 collection and no generation-1/2 collections.

Progress raw elapsed observations ranged from 0.279031341–0.338895032 seconds eager and 0.213452453–0.244475685 seconds lazy. These observations retain tiering, scheduling and GC variation and establish no speed ranking. Broad-loop raw timings and allocation totals are retained in the [validation record](validation/dependency-property-storage/README.md).

Freezable still records observed values in its separate read cache, and mutable per-owner default collections can still allocate. The zero-allocation read/clear/enumeration rows describe ordinary unwritten DependencyObject cases already measuring zero on both sides. These observations do not infer object layout, native memory, rendering throughput, native WPF parity or all-platform behavior.

## Validation

Strict Release builds and all Core 27/27 and WindowsBase 113/113 tests passed on Linux across .NET 8, 9, 10 and 11. Full Presentation regression passed 955/955 on .NET 10: 1515 admitted tests in total, with zero build warnings/errors and no new suppressions or analyzer configuration changes. The eager enumeration prerequisite also passed all 113 WindowsBase tests on .NET 10 with the new storage fixtures. Passing the optional clear dictionary by value again in an independently strict-built negative variant caused precisely the first-layer reentry test to fail (112 pass, 1 fail) using the identical compiled candidate test binary. See the [guarded raw receipts](validation/dependency-property-storage/README.md).
