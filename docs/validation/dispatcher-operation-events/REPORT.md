# Dispatcher operation event evidence

This slice adds the two canonical events and operational terminal delivery, plus the shutdown/timer cleanup required to deliver handlers outside internal locks. It does not certify the complete dispatcher or native WPF edge policies.

## Baseline and composition

The original isolated section pulled published `7dd1f59d89a4ad355aeb30b4828808260d60d453`. Its source-matched eighteen-file closure is `/tmp/rpf-dispatcher-result-root/products`; the frozen original caller and products remain under `artifacts/dispatcher-operation-events/baseline`. The original strict SDK build reports four CS1061 errors. The same genuine-reference binary already passes its healthy control and fails the missing event accessor on that baseline.

After the historical candidate passed its gates, the section pulled published `2cfe9c740b6ff1cadcc0ed15c2f8f53d941f8439` under the shared pull lock. The final composition starts with the guarded eighteen products from `/tmp/rpf-freezable-nullable-root/products`, rebuilds WindowsBase, its facade and PresentationFramework, and compiles the current WindowsBase test actor. Historical receipts are retained separately from this composition.

## Selected contract and storage

Public metadata from WindowsDesktop reference pack 10.0.13 supplies the two event definitions and four accessor contracts. The comparator checks flags, names, raw custom attributes, recursive nullable metadata and parameter shapes. No Microsoft method bodies or implementation code are read or executed.

The lazy subscription carrier reuses the existing completion slot and retains the original task-completion source. The private completion field loses `InitOnly`, and the readonly Boolean declaration moves before the mutable slot to satisfy the repository's member-order analyzer. Private metadata is therefore intentionally different. Base field count stays eight, derived operation types add no fields, and each raw x64 instance remains 80 bytes. Public task identity stays stable before and after subscription and terminal transitions.

## Operational policies and checks

The terminal winner settles the task before delivering its immutable eligible snapshot outside queue, carrier and cancellation gates. Completion includes task faults. Late subscription does not replay. Persistent subscriptions retain targets until removal or operation collection. The first handler error stops subsequent handlers without altering the task outcome; legacy callback failure wins when both legacy callback and completion handler throw.

Twenty-five new tests cover typed/untyped delivery, owner and physical foreign threads, cancellation, first-error identity, reentry, cutoff races, shutdown and timer identity. Four friend-access latches pause actual terminal operations before task settlement. Bounded first-subscription overlap tests accept either legal overlapping outcome while requiring strong before/after controls, stable task identity and no duplicates. They do not force every machine-instruction interleaving.

Five shutdown controls include reflection-based attachment to the timer's existing private pending operation. This is an internal integration control for handler exposure, not a newly exposed public timer API. Identity-only unregister avoids virtual `Equals` callbacks while locked. Clearing pending work and unregistering before abortion preserve a nested timer restart.

Six lifetime scenarios retain a live dispatcher thread and task. They first prove subscriber/operation ownership, then prove subscriber collection after explicit removal and operation collection while the task remains held. Retention before removal is intentional event ownership.

## Allocation and timing

Frozen existing actors retain 168 bytes per ordinary action operation, 200 bytes per typed operation and zero bytes for warmed cached result access. New subscriber probes measure 272 bytes for a subscribed action, 304 for typed, 352 for the subscribed-abort scenario, and zero for cached single-handler add/remove on an existing carrier. The 104-byte carrier is paid on first nonnull subscription; null subscriptions do not allocate it.

Two earlier short-warmup probe attempts observed one 128-byte initialization charge across 20,000 measured iterations and failed the exact control. Their sources, binaries and failure receipts are preserved. The final harness matches the original actor's 20,000 warmup/200,000 measured iterations and warms the timestamp API before its allocation fence; it retains the exact 168-byte requirement. No product change or relaxed target hides those failures.

Seven counterbalanced samples use the same frozen actors, GC cap and disabled tiering. Action candidate/before ratios span 0.274–1.747; typed ratios span 0.577–5.846. Shared-host variation prevents a credible CPU improvement or regression conclusion. Initial nonpaired samples also used differing GC caps and are retained as diagnostic history only.

## Limits

Linux managed execution and public-reference metadata establish only the stated evidence. Native Windows comparison, macOS execution, mobile behavior, mutable priority and complete dispatcher API parity remain outside this slice. The first-error, late-subscription and winner-thread edge policies are explicit portable behavior pending a native Windows oracle.

## Final composed results

The final `2cfe9c74` composition passes strict WindowsBase, facade, PresentationFramework and fresh WindowsBase-test builds with zero warnings/errors. It passes 283 WindowsBase tests (including 25 new cases), the retained 1,512-test PresentationFramework actor whose 241 combined WB/PF source inputs match the published foundation epoch, and the retained 159-test Skia actor: 1,954 passed, none failed or skipped. The latter two actors are reused binaries, not freshly compiled in this slice.

The unchanged genuine binary and the SDK-compiled binary each pass both healthy and subscription entries with marker 31 on the actual final private RPF closure. Event metadata equality, lifetime controls, default allocation controls, cached-result identity and subscribed costs also pass on that closure. An initial runner copy used a `net10.0-windows` output directory after the portable SDK correctly emitted `net10.0`; that staging failure is retained and corrected without changing product code, caller source or assertions.

The exact scoped files and receipts are under `records/` and pinned by `source-files.sha256` and `proof-files.sha256`. Product and retained-actor hashes identify local execution inputs; binaries are not shipped as source evidence. The before producer-continuity check intentionally reports the three edited Dispatcher files; two new partial files are separately guarded. This is an expected source delta, not a passing unchanged-source assertion.
