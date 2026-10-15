# DependencyObject sealed equality validation

Parent is published `3ca206619a69577161aeb9be8cda6b8fbbb486cc`, followed by an
ff-only public main pull under the shared lock. All 521 producer input guards
and 18 frozen products002 guards passed before reuse. No whole baseline product
build was repeated. Dirty root changes and the pending notification parameter
feature were not imported.

Only two product methods are added: sealed `Equals(object obj)` using reference
identity, and sealed `GetHashCode()` using `RuntimeHelpers.GetHashCode(this)`.
The class and public parameterless constructor remain extensible. The source
proof checks 107 existing bodies/initializers unchanged with exactly two additions.
There are no new fields, owner guards, side tables, allocation expressions or callbacks.

Pinned WPF 10.0.13 public metadata has `Public, Final, Virtual, HideBySig` for both
methods, no new virtual slot, an oblivious `obj` and no semantic/dataflow attributes.
Candidate matches these declarations, NRT positions, method/parameter flags and
semantic attributes. Its `Equals` carries compiler `NullableContext(0)` to express
that oblivious boundary inside an otherwise nullable-enabled class. Raw carrier
encoding differs from the reference; the comparison explicitly normalizes only
nullable carriers and compares the resulting per-position NRT separately. No
suppression attribute was emitted. Method bodies of Microsoft reference stubs
were never read or executed.

The initial direct `base.GetHashCode()` was rejected by repository analyzer
SST1447, which assumed value equality. The orchestrator approved the CLR identity
hash service instead; no suppression or API extension was introduced.

## Frozen source and binary evidence

The positive source builds strictly against genuine WPF and the actual RPF SDK.
The genuine binary was frozen before product edits. On the old closure its real
identity and foreign-thread checks pass, while declared-final shape is false.
The same DLL on the candidate passes all three. This demonstrates restoration of
missing final declarations while preserving the existing ordinary identity behavior.
Numeric hashes are not compared between processes or claimed to match native WPF.

The unchanged negative source is rejected by genuine WPF with exactly two CS0239
errors. The old actual RPF SDK admits it with zero warnings/errors. The repaired
SDK rejects the same source with the same two CS0239 diagnostics. Ordinary WPF
source never relied on these prohibited overrides; migration applies to RPF-only
consumers that used the former extra extensibility.

Managed allocations across 4,096 warmed owner-thread iterations in the same frozen genuine actor:

| Operation | Before | After |
| --- | ---: | ---: |
| Two identity comparisons | 0 B/iteration | 0 B/iteration |
| Identity hash | 0 B/iteration | 0 B/iteration |
| DependencyObject construction | 120 B/iteration | 120 B/iteration |
| Positive byte-array control | 4,120 B/iteration | 4,120 B/iteration |

Raw elapsed ticks are retained as diagnostics; this shared-host run makes no CPU
performance claim relative to the baseline or native WPF. The foreign-thread case
only verifies that existing RPF identity operations acquired no new DP access
restriction; native Windows/macOS behavior has not been executed.

## Ownership test migration

Three unsupported DO-derived helpers were removed, preserving real assertions:

- The foreign logical owner uses ordinary ContentControl identity; rejection,
  original membership, parent references and later clearing remain checked.
- Separate real FrameworkContentElement instances retain their actual parent,
  replacement, protected hook payload and logical-enumerator checks.
- Distinct ordinary FrameworkElement children retain visual/logical replacement
  and removal checks. The impossible custom-DO equality callback/counter is gone.

A new plain `EqualPayload` test exercises legal adversarial value equality in the
actual content publication comparison. It requires observed Equals calls and
checks the actual next content identity, logical membership, exact protected
old/new hook payloads and clearing. Other legal value equality overrides remain
unchanged. Fresh WB/PF actors are mandatory: a frozen RPF-only actor containing
now-prohibited overrides is not a valid post-change runtime test fixture.

## Build and runtime gates

| Gate | Observed result |
| --- | --- |
| Genuine positive source / original SDK positive source | Both 0 warnings/errors, 7.20 s / 8.43 s |
| Candidate actual SDK positive source | 0 warnings/errors, 4.97 s |
| Negative genuine / original SDK / candidate SDK | Two CS0239 / 0 warnings/errors / same two CS0239 |
| Final strict WindowsBase / facade / PresentationFramework | 0 warnings/errors, 6.13 s / 4.19 s / 24.15 s |
| Fresh WindowsBase / presentation test actors | 0 warnings/errors, 6.92 s / 46.25 s |
| Fresh WindowsBase suite | 176/176, no failures/skips, 2.775 s |
| Fresh presentation suite, serial | 1,489/1,489, no failures/skips, 6.503 s |

The new plain-payload comparison case and all retained real ownership assertions
pass in that complete presentation run. The serial policy avoids the previously
recorded unrelated global-resource-version test interference; no test assertions
were weakened and this receipt does not certify every parallel schedule.

Core/System.Xaml/PresentationCore are guarded unchanged prerequisites. The new
WindowsBase, facade and PresentationFramework products are actually built in the
isolated worktree. Actor runtimes overlay the coherent 18-product closure in
separate directories without modifying frozen root files. No SDK/native test
runtime copies or browser changes are included in this feature.

All executed validation is Linux/.NET 10. This bounded feature does not claim
complete DependencyObject/WPF API or behavioral parity. Notification argument
repair, public value-method virtual shape and other work remain separate.
