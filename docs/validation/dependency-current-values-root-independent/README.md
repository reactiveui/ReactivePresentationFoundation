# Current root source-preserving current-value review

Independent P1 integration gate over sealed/oblivious root parent `b2232f5`. The actual preceding equality products and current P1 products each form a guarded 18-file closure. [Root regressions](../dependency-current-values-root/README.md) separately report 240 fresh WB, 1,512 fresh presentation and 159 retained Skia tests: **1,911 passed**, zero failures/skips. Historical [P1](../dependency-current-values-revision/README.md), [acceptance-boundary](../dependency-current-values-boundaries/README.md) and [peer review](../dependency-current-values-boundaries-independent/README.md) records retain their original source epochs and counts.

The bounded current gate passes:

- All **7,230 raw public/protected projection rows across six assembly families** are identical, including recursive nullability, custom attributes, parameter contracts and facade forwarding. No compiler-attribute or nullable normalization is applied. The current sealed identity overrides remain intact. The hashed full projections stay in ignored artifacts; [the result](six-family-surface.json) records zero changed/added rows.
- All **12 DependencyObject instance fields** preserve their types, flags, attributes and recursive nullable states. Ordinary construction remains 120 bytes.
- The unchanged original genuine primary binary (`699f794c…`) and fresh actual SDK primary binary each pass seven markers. On the actual baseline, ExistingLocalControl and BindingIdentity already pass; the other five markers fail. Those failures and numeric exits remain in [calls.json](calls.json).
- Both genuine and actual SDK pending-expression callers pass the five available installed cases: attached getter/OneTime, converter/OneWay and OneTime, validator/OneWay and OneTime. Current values, raw initial sources and expression identity survive style changes and recoercion; one-way source notifications advance while one-time state remains stable; clearing removes the binding. No unprovided attached-getter/OneWay fixture is implied.
- Both paired callers pass the two canonical retirement cases and five canonical local-expression failure/control cases. Before raw acceptance, original lookup/coercion/validation failures retain the accepted current modifier and preceding raw source. Newer current requests win; pending wrappers do not overwrite the accepted winner. The existing UnsetValue policy commits raw 30 while retaining effective 20, then fresh coercion reveals 30. These are recorded RPF policies, not native WPF observations.

[call-gates.json](call-gates.json) explicitly asserts 14 primary markers, 10 installed-expression states, four retirement states, 10 failure/control states and 12 allocation cases. The 87 original observer invocations include unchanged baseline observations and 24 measurements. Nine supplemental private contexts trace all four genuine/actual-SDK pairs and the preceding field baseline, with actual loaded paths/hashes and no default-context candidate products; their result policies are asserted separately from loader ownership.

The two pre-installation getter-admission modes remain observational and unchanged: later admission produces `source-initial`. They are **deferred**, alongside P2 ordinary refresh authority and broader producer/native policies. After a raw assignment has actually been accepted, a later coercion failure retains that new raw assignment; this proof does not promise rollback of accepted writes. Root's separate suite covers all raw layers, RPF-specific template helpers, post-acceptance failures, cloning, freezing, lifetime and thread-affinity scenarios.

The same frozen allocation actors report:

| Bytes | Before | Current |
| --- | ---: | ---: |
| Construction | 120 | 120 |
| Warm read | 0 | 0 |
| Warm current replacement | 0 | 56 |
| Positive control | 4,120 | 4,120 |
| First modifier, warmed code, 0/1/16/256 raw locals | 648/0/0/0 | 800/504/896/8,624 |
| Process-first request, 0/1/16/256 raw locals | 7,336/0/0/0 | 7,480/504/896/8,624 |

The current process-first zero-local delta is **+144 bytes**, distinct from historical epochs. First promotion includes a one-time raw-store copy; process-first zero-local figures include initialization. The publication stack structure grows 48→80 bytes and the new source stamp occupies 24 bytes; those are layout diagnostics, not heap allocations. Warm measurements use 4,096 requests, boxes/setup outside the interval, and verify the same thread. [Raw allocations](allocations.json) retain elapsed ticks without supporting CPU ranking or native WPF memory parity.

[guards.json](guards.json) binds explicit passing counts for 535 producer inputs, 240 combined test sources, both 18-product closures, both 66-file private runtimes and 18 selected actor/tool/source inputs. [SDK receipts](sdk-receipts.json) bind all four strict zero-warning/error builds and 24 identical product reference copies. [summary.json](summary.json) binds current implementation/facade/framework hashes. Full check logs and large metadata projections stay ignored.

The new small metadata/private-owner helper uses strict compiler checking, with repository analyzers disabled only for this observation tool. Its first attempt referenced a net11 MetadataLoadContext from net10 and failed with nine errors. A trailing `printf` masked that enclosing command's failure; the child exit was not separately captured. The raw failed log is preserved and hashed. The corrected compatible reference builds with `set -e`, zero warnings/errors, and passes all checks; the summary keeps both outcomes.

Reproduction sources are [the original observer](../../../../validation/DependencyCurrentValues/Observer/Program.cs), [pending observer](../../../../validation/DependencyCurrentValues/PendingObserver/Program.cs), [public callers](../../../../validation/DependencyCurrentValues/README.md), and the small helper under [tools](tools). `run-callers.sh` records frozen actor paths and commands; `check-calls.jq` records exact acceptance assertions. The helper's `surface BEFORE AFTER NEW-OUTPUT` compares all six families, and `probe RUNTIME FIXTURE TYPE METHOD NEW-OUTPUT` emits ownership receipts. Use fresh output paths. Only Microsoft public reference contracts were used; no Microsoft implementation body or native UI was inspected or executed.
