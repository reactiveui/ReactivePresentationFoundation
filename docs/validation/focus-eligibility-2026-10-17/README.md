# Focus eligibility and control evidence — 2026-10-17

The [consumer guide](../../focus-eligibility-contracts.md) describes queued eligibility repair, immediate detach cleanup, reentrant focus transfer, control defaults, property ownership, and TextBox inset behavior. Acceptance is bounded to the changed executable members and their supporting tests, not complete keyboard, layout, control, or native input parity.

The independent actual-product child on **.NET 10.0.13** passed **115 tests with zero skipped**, exit 0 without timeout. The original 102 cases were supplemented by 13 meaningful cases across 11 methods. The final whole-member coverage gate passed at **346/346 executable lines (100%)** and **149/150 branches (99.333%)** against a 98% minimum for each. The remaining `TextBox` background fallback branch (`Background ?? Brushes.White`) remains in the denominator.

## Frozen execution and coverage provenance

Execution used the frozen V1538 actor: six physical modules with deterministic PDB/source closure covering **1,091 source documents**. The retained strict third PresentationFramework build succeeded in **55.29 seconds**, with zero warnings and errors. This establishes the frozen actor boundary, not execution of later workspace or current-main changes. No new physical-platform matrix, native Rust build, or windowed execution is claimed.

The authoritative gate is `changed-method-coverage-third-source-corrected.json`, evaluated against the unchanged raw `coverage-second.cobertura.xml` from `second-launcher`. It supersedes the second coverage receipt, whose Panel source hash described a later producer file containing an added content-property attribute. After all builds had finished, the evaluator's producer Panel source was temporarily replaced by the frozen source, the same raw report was reevaluated, and an EXIT trap restored the actual producer source; a subsequent byte comparison confirmed restoration. This corrected receipt's 11 source hashes match the frozen snapshot. It is a source-identity correction, not a third test execution.

The preserved V1537 scope maps 43 changed hunks to complete changed executable members. It retains all branches in those members and includes partial static-constructor field-initializer closure in `UIElement.Clipping.cs` and `Control.ContentAlignment.cs`. Non-executable declarations do not enter the coverage denominator. The scope and review manifests are historical planning inputs; the corrected final receipt supplies the accepted outcome.

## Retained reproduction fixture

[FocusEligibilityParityV1583](../../../validation/FocusEligibilityParityV1583/README.md) retains the portable fixture, explicit six-module `CandidateDir` requirement, closure guard, linked-test inputs, supplemental cases and byte-preserved scope manifests. Its test sources match the private cases. The relocated fixture compiled successfully with zero warnings/errors in **4.32 seconds**, then again in **4.03 seconds** with `TestsSourceRoot` selecting the retained frozen linked tests; the 115-test execution claim belongs to the original private fixture, not a separate execution of the relocated project.

Evidence retention includes the frozen source snapshot, private fixture configuration and linked source snapshots, portable fixture, review/evaluation tools, shared six-module closure proof, strict build log, actual child output, raw coverage and all coverage revisions. Temporary absolute paths in raw receipts describe the original run and require substitution for reproduction. The six actor binaries, PDBs and runtime dependencies must be supplied separately; this is an audit capsule, not a self-contained executable distribution.

## Archive status and limits

The sealed [evidence archive](evidence.tar.gz) and [outer SHA-256 manifest](SHA256SUMS) are retained here. Independent extraction passed the outer archive hash, every inner manifest hash, actor and execution binary pins, all 11 frozen source identities against the corrected third gate, and a byte comparison of the 13 supplemental cases. No DLLs, PDBs, signing keys or raw profiling files are included.

The archive contains `results/` (all V1555 results, including the linked-test snapshot), `sources/` (the V1538 source snapshot), `proof/` (strict framework build log, actor and execution hashes, and the 1,091-document PDB review), and `fixture/` (portable and private fixtures, frozen linked tests, tools and shared package configuration). Replay requires separately supplied matching actor binaries and dependencies, and `TestsSourceRoot` pointing to the extracted `fixture/linked-tests` root. Current repository tests include later TextBox wrap work and require a new actor.

The [earlier keyboard focus receipt](../keyboard-focus-2026-10-17/README.md) preserves its separate upstream physical-platform and sample-build observations. Its whole-Keyboard coverage figures do not replace this selected-member result. This record does not establish a genuine Windows WPF runtime comparison, full current-main integration, complete focus navigation/scopes, operating-system text services, or native window focus integration.
