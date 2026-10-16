# Dependency-property publication during callback reentry

RPF keeps an accepted nested assignment when an earlier coercer, getter,
comparison or property-change callback returns. A stale effective-value attempt
cannot overwrite a newer accepted value. Ordinary WPF property APIs and their
nullable contracts remain unchanged; application code needs no migration for
this correction.

Raw source admission and effective publication retain separate ownership. A
late binding value can remain its expression's raw base even when a distinct
nested effective value wins. An explicit later `CoerceValue` can then refresh
that accepted base. A callback that throws before raw admission preserves the
previous base and current modifier, along with the original exception.

A hidden style or template update preserves a valid higher expression transfer
when the selected raw source and accepted current modifier remain unchanged and
the nested effective write keeps the same object identity. A distinct value,
including a distinct object that compares equal, still supersedes older effective
attempts. The correction adds no retry loop and preserves existing expression
ownership checks.

The guard uses a transient thread-local chain, cleared in `finally`, with no new
`DependencyObject` instance fields or global target map. The Linux .NET 10 x64
allocation actor counts 4,096 operations after 128 warmup operations:

| Operation or layout | Previous implementation | Corrected implementation |
| --- | ---: | ---: |
| Ordinary `DependencyObject` construction | 120 B | 120 B |
| Warm cached `GetValue` | 0 B | 0 B |
| Warm `CoerceValue` attempt | 0 B | 48 B |
| Warm `SetCurrentValue` | 56 B | 104 B |
| New-owner initial assignment actor | 784 B | 880 B |
| Current modifier request, shallow size | 56 B | 56 B |
| Effective publication structure, stack size | 80 B | 88 B |
| Active publication frame, shallow size | absent | 48 B |

Source-priority certification adds callback-free source lookups and an actual
Core cached-value read before effective writes. The linked evidence includes
five interleaved timing batches and their ranges. These shared-host samples
measure the correction's cost; they do not establish native WPF performance.
Pooling and further optimization remain separate work.

The isolated Linux gate passes 285 WindowsBase, 1,528 Presentation and 159 Skia
tests: 1,972 total, with no failures or skips. The [current integration](validation/dependency-refresh-authority-root/README.md)
also preserves Dispatcher events and passes 310 WindowsBase, 1,528 Presentation
and 159 Skia cases: 1,997 total. This includes live idle-thread
collection with a retained-owner control, failed and successful nested writes,
freeze publication, source-priority tests and real post-write equality callbacks.
The existing lower-style binding regression remains unchanged and passes.
Strict product and affected test builds report zero warnings and errors.

[Validation records](validation/dependency-refresh-authority/README.md) describe
the unchanged genuine WPF-reference callers, actual SDK fixtures, source epochs,
API/layout checks, historical failures and allocation/timing observations.
Windows and macOS runtime validation remains outstanding for this slice.
The later [animation bridge](animation-publication-authority.md) adds accepted
clock, handoff and evaluation boundaries and a 2,099-case composed Linux gate.
Child-subproperty producer acceptance, binding admission and the canonical
`InvalidateProperty` API remain separate work. Private template
protocol tests do not claim simultaneous installed local/template binding support
in `FrameworkElement`.
