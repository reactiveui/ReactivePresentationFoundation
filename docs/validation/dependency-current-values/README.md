# Source-preserving current-value validation

This is the bounded `SetCurrentValue` behavior prerequisite for later dependency-property invalidation work. It preserves the existing public API and raw value sources. It does not add `InvalidateProperty`, force binding source reads, change animation ownership, or implement a broader fence for ordinary reentrant raw writes.

The frozen baseline is commit `45a514ca12f2056af776cbd9776a2cf9fc61fcf8` plus the previously reviewed sealing-only product patch. Before product edits, all **517 producer-source hashes** matched the root's coherent 18-file sealing closure. Those source-matched root products were reused transparently. The final closure changes only the WindowsBase DLL, PDB and XML; the other producer inputs and the preapplied Freezable sealing source remain unchanged.

[The generated summary](summary.json) retains before/after observations, exact binary hashes, test failures and report hashes. [Records](records/) retain the build logs and source/product/actor guards. Large test reports remain in ignored `artifacts/dependency-current-values`; their SHA-256 hashes and counters are published in the summary. The C# evidence application can regenerate the summary from those artifacts.

| Gate | Frozen baseline | Final |
|---|---:|---:|
| Same fresh WindowsBase test DLL | 163 passed, 22 failed | 185 passed |
| Root's unchanged sealing WindowsBase actor | Previously passed | 169 passed |
| Root's unchanged presentation actor | Previously passed | 1,488 passed |
| Root's unchanged Skia actor | Previously passed | 159 passed |
| Original genuine-WPF callers | 2 of 7 markers passed | 7 of 7 passed |
| Original actual-SDK callers | 2 of 7 markers passed | 7 of 7 passed |

Every final suite has zero failures and skips. The source and product compilers completed with zero warnings/errors. The actual SDK also rebuilt the same physical caller source against the final runtime with zero warnings/errors, and that new binary passed all seven marker callers. Its distinct DLL hash is recorded separately from the unchanged original actor. Two additional observation callers retain animation-base and first-coercion-error results without claiming unexecuted native WPF edge policies.

Tests cover each raw priority layer, pre-promotion and nested source writes, unresolved default-style lookups, rejected validation with an accepted nested write, getter/coercion reentry, default-equal values, raw versus current clones, controlled child retention/release, hidden raw/current/coerced freeze descendants, validation/coercion that freezes during the request, preservation of the first callback exception, and immutable reads from a distinct thread. Pending values are excluded from the freeze graph. Pending reservations normalize before immutable publication; subscription detachment and child-link cleanup between normalization and publication contain no user callback.

Metadata-only checks compare all **460 existing exported public/protected declarations**, including recursive nullable positions: before and after match. The **12 DependencyObject instance fields** also match. Genuine WPF's public metadata and XML are reference evidence only; Microsoft implementation bodies were not inspected. Existing RPF declaration differences, including the pre-existing virtual `SetCurrentValue` extension, are preserved in this behavior slice and remain separate API-audit work.

| Allocation case, bytes per operation | Before | After |
|---|---:|---:|
| Ordinary construction | 120 | 120 |
| Warmed `GetValue` | 0 | 0 |
| Warmed current replacement | 0 | 56 |
| 4,096-byte allocation control | 4,120 | 4,120 |
| First modifier, 0 raw locals, warmed code | 648 | 800 |
| First modifier, 1 raw local, warmed code | 0 | 504 |
| First modifier, 16 raw locals, warmed code | 0 | 896 |
| First modifier, 256 raw locals, warmed code | 0 | 8,624 |
| Process-first current request, 0 raw locals | 7,312 | 7,448 |
| Process-first current request, 1 raw local | 0 | 504 |
| Process-first current request, 16 raw locals | 0 | 896 |
| Process-first current request, 256 raw locals | 0 | 8,624 |

Arguments are preboxed and setup is outside the measured interval. The first-modifier cases warm code on a different owner; the process-first cases make their first current-value request in a fresh observer process. Cold zero-local figures include first-use initialization and are not steady-state costs. Warm replacements use 4,096 operations. All measurements verify the allocating thread remains unchanged. Ticks are diagnostic and do not substantiate a speedup claim.

The correctness implementation allocates a concrete **56-byte request record** rather than recycling callback authority. Promotion copies existing raw locals once, accounting for the larger first-request costs. Source stamps use **24 bytes of managed stack structure**; the existing publication structure grows from **48 to 80 bytes**. Those sizes are measured with `Unsafe.SizeOf` after the allocation interval and do not imply additional per-object fields. Pooling and optimization are deferred to a separately reviewed section.

Execution was on Linux with .NET 10. Windows, macOS and native WPF execution remain pending. Binding expression projection through `ReadLocalValue`, native failure/equal-source edge policies, broader source invalidation and ordinary raw-write stale publication remain explicit follow-ups.
