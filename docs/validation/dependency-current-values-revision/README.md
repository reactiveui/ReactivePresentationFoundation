# Revised current-value validation

This is the authoritative P1 result, including preservation of an installed local expression's pending initial raw value. The [original P1 evidence](../dependency-current-values/README.md) remains historical. No P2 mutation fence, `InvalidateProperty`, pooling or binding-constructor refactor is included.

The fresh normal worktree started at published `ad29365` and performed a locked `--ff-only` pull to `950fe152458fea57c496b59f96dc12f8065a2e03`. Of the supplied root's 522 producer hashes, 521 matched; a newer facade forwarder was the only managed producer difference. That facade was rebuilt once, with zero warnings/errors, over the matching frozen WindowsBase. The resulting corrected 18-file baseline and all 522 current producer hashes were frozen before applying P1. The revision then used normal WindowsBase, facade and presentation projects, with frozen dependencies, repository analyzers, nullable warnings as errors and one compiler at a time. It did not use temporary source substitution.

Peer review identified a concrete P1 defect: during an installed binding's initial getter, converter or validator, `SetCurrentValue` invalidated the expression's entire raw request. Its old source was discarded. A lower style could then replace the current value despite the binding expression remaining attached. The bounded correction invalidates only the old effective request. The existing source stamp permits the pending raw expression base to commit beneath the newer modifier and rebases the modifier to the actual local origin. No presentation producer code changed.

[The generated summary](summary.json) contains original, historical-P1 and revised observations, report counters/failure names and SHA-256 guards. [Records](records/) contain the exact source/product/actor manifests and strict build receipts. Large TRXs remain in ignored artifacts with their hashes published; they are not duplicated in the repository.

| Same unchanged actor | Before P1 on corrected baseline | Revised P1 |
|---|---:|---:|
| Fresh WindowsBase | 204 passed, 22 failed | **226 passed** |
| Fresh presentation, including six new cases | 1,488 passed, 6 failed | **1,494 passed** |
| Retained presentation actor | Previously passed | **1,488 passed** |
| Retained Skia actor | Previously passed | **159 passed** |

Every final suite has zero failures and skips. Product and test compilers completed with zero warnings/errors. One initial presentation test build required only a repository-analyzer correction from a backing field to the C# `field` syntax; its runtime behavior and the frozen genuine/SDK source were unchanged.

The original seven genuine-WPF marker callers and seven original actual-SDK marker callers pass unchanged. The actual SDK also rebuilt and ran those seven callers against this revision. Separate unchanged genuine and SDK pending-expression binaries verify installed getter, converter and validator cases: current remains effective; raw source remains `source-initial`; expression identity survives style application/removal and recoercion. A later source notification changes a one-way binding to `source-next`; a one-time binding keeps its current/initial state. Clearing the binding returns to the metadata default. Fresh genuine and actual-SDK builds of the same pending source have zero warnings/errors, and the fresh SDK binary passes the same checks.

Metadata-only comparison shows all **476 existing public/protected declarations**, including recursive nullable positions, unchanged across this revised baseline and implementation. The **12 DependencyObject instance fields** also match. Microsoft reference metadata/XML were used without inspecting implementation bodies. Existing declaration differences and binding-expression projection through `ReadLocalValue` remain separate API work.

| Bytes per operation | Before | Revised |
|---|---:|---:|
| Ordinary construction | 120 | 120 |
| Warmed read | 0 | 0 |
| Warmed current replacement | 0 | 56 |
| 4,096-byte allocation control | 4,120 | 4,120 |
| First modifier, 0 raw locals, warmed code | 648 | 800 |
| First modifier, 1 raw local | 0 | 504 |
| First modifier, 16 raw locals | 0 | 896 |
| First modifier, 256 raw locals | 0 | 8,624 |
| Process-first request, 0 raw locals | 7,424 | 7,552 |
| Process-first request, 1 raw local | 0 | 504 |
| Process-first request, 16 raw locals | 0 | 896 |
| Process-first request, 256 raw locals | 0 | 8,624 |

The unchanged allocation actors prebox values and perform setup outside the interval. Warm replacement measures 4,096 requests; first-modifier cases warm code on another owner; process-first cases perform their first current request in a fresh observer process. Cold zero-local figures include first-use initialization. Same-thread checks pass. A concrete request record costs 56 bytes per warmed call, and initial promotion copies the existing raw dictionary once. Private stack layout remains 24 bytes for the source stamp and grows from 48 to 80 bytes for the publication structure. No speedup or native-WPF performance ranking is claimed.

The pre-installation binding getter case is explicitly deferred. Its callback sees a binding reservation before an expression is installed, and later admission replaces the current value with `source-initial`. That behavior is identical on the corrected pre-P1 baseline and this revision. It is not included in the installed-expression fix or claimed as native WPF behavior. A follow-up should either defer initial observer source reading until expression installation or carry explicit reservation/source authority through construction and first transfer, with cleanup, subscription and reentry proofs. It must preserve one-time and source-change policies rather than forcing `UpdateTarget`.

Execution was on Linux/.NET 10. Windows, macOS, native WPF ordering observations, broad source invalidation and ordinary raw-write stale publication remain follow-ups.
