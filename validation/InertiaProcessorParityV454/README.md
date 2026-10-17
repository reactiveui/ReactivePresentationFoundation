# InertiaProcessor2D V454 genuine public oracle — V466 bounded snapshot preparation

This capsule prepares independent public observations of the exact 27 canonical InertiaProcessor2D declaration rows from V440, using the accepted behavior quartet and the separately owned V439 immutable value/event classes. It establishes no runtime availability, observed row count, expected output, coverage or parity. Preparation used only source reads/edits/copies and hashes. No build, runtime, tests, Git, Python, Node, binary inspection/extraction or product edit was performed. Root alone executes, reviews and pins genuine evidence.

V466 repairs the caller's storage design after root's original V454 availability passed but full capture failed. Preserve `/tmp/rpf-inertia-processor-v454-genuine-001` unchanged, including its original failed `genuine-full.raw.json`: the host's outer-envelope serialization raised `System.ArgumentException` for JSON value length 668413783 at CallerHost/Program.cs line 72. The original caller source SHA256 was `4bc6f686f81f3eb0748bb8bebce6427f6de5525a715a196bca84cd28a6820a86`. That failure is not accepted full output or an expected oracle. No host protocol, diagnostic field, public input, scenario ID, call sequence or getter-read timing changes in this repair.

The source cause is repeated full retained-event histories after every call, plus repeated before/after state, float wrappers and immutable args/value getters across traces. `Retained()` already returned an immediate array; it did not retain a live growing event list. Nevertheless, the repeated whole-history snapshots create quadratic output within each trajectory. `Finish()` also exposed its mutable calls/events lists, although the existing scenarios did not mutate them after finishing. V466 freezes those lists to arrays, JSON-freezes each completed actual observation immediately in `Rows.Add`, and losslessly factors identical immutable JSON object subtrees across Run into a stable-ID table. No actual reading is omitted, delayed or replaced by a predicted value. Availability remains its original single inline row so the unchanged host gate remains valid.

GenuineCaller compiles against the official Desktop 10.0.13 System.Windows.Input.Manipulations reference. Its actual actor is the distinct retained Desktop 10.0.12 genuine runtime, using original owner System.Windows.Input.Manipulations version 10.0.0.0, ECMA token b77a5c561934e089. Both exact input SHA256 values and the retained runtime package are pinned in Guidance/input-identities.sha256; see Guidance/PROVENANCE.md. PREPARED.sha256 pins this complete preparation. Copied MIT source guidance is read-only context, never an executable input or expected-output generator.

The caller invokes typed public constructors, origin and behavior accessors, all three SetParameters dispatches, event add/remove, Process(Int64) and Complete(Int64). Real Delta and Completed events supply all immutable data. It never invokes internal constructors, creates uninitialized objects, reflects private members, forges event args, drives devices or calls native helpers. Inertia events exercise the 43 relevant shared declaration rows; the four StartedEventArgs rows in the full 47-row shared contract belong to the manipulation processor and are not falsely claimed as inertia coverage.

Root runs from /workspace/ReactivePresentationFoundation, choosing a fresh absolute destination:

```sh
bash validation/InertiaProcessorParityV454/capture-genuine.sh /tmp/rpf-inertia-processor-v466-genuine-001 Availability
```

Availability creates and configures a real processor, calls Process at 1000000 and 1010000 ticks and Complete at 1020000, and positively requires two Delta events, one Completed event, sender identity and stopped final state. Its single successful row includes all actual call returns, full before/after public state and every immutable event getter. The host rejects wrong owner/version/token and reference actors. Availability alone is not inferred from successful compilation/loading, metadata, a thrown expected exception, previous oracle cohorts or source guidance. Preserve all failed diagnostics and stop on failure.

Review the original availability exit/stderr/raw JSON, availabilityEstablished, actual actor/caller/loaded closure identities, full source/reference/runtime/frozen before-and-after guards and PDB source-checksum evidence. Then root reuses the exact unchanged frozen binaries and runtime without rebuilding:

```sh
bash validation/InertiaProcessorParityV454/capture-full.sh /tmp/rpf-inertia-processor-v466-genuine-001
```

The alternate capture-genuine.sh fresh-directory Full form still requires successful availability first. Every host Run repeats its availability gate. Captures retain original raw JSON/stderr/exit codes, full frozen runtime directory, caller/host DLL/PDB/deps/runtimeconfig, exact sources and compiler PDB documents, toolchain/build logs/assets, PE owner/MVID/reference flags/assembly references, all loaded/default BCL binding identities and exhaustive SHA256 manifests. Before/after guards run on failure too. Scripts are adapted from current V413 wiring, with this caller identity and single active availability trace. Only ordinary installed BCL dependencies may fall back to the default load context; genuine RPF bindings fail the host.

Public entry points are InertiaProcessorReferenceCalls.Availability() and Run() in InertiaProcessorReferenceCaller.dll, returning insertion-ordered arrays of unique {id,observation:{result,error}} rows. IDs use invariant integer/hex formatting; duplicates fail and an explicit bound refuses more than 10000 rows. Run's source-derived count is exactly 7476 scenario rows plus one final `corpus/immutable-snapshots` table row, for 7477 outer rows. Availability has exactly one inline row. The caller checks the exact scenario count rather than only a generous upper bound. These are designed counts, not observations; root must derive actual counts/IDs from the original fresh capture. There are no expected goldens in this preparation.

The direct per-culture count is:

| Family | Formula | Rows |
| --- | --- | ---: |
| Construction | 1 | 1 |
| Scalar writes | 3 states × 15 fields × 33 bit patterns | 1485 |
| Behavior replacement/dispatch | 3 states × 3 behaviors × 5 replacements | 45 |
| Trajectories | 8 dimensions × 2 target modes × 3 starts × 4 velocities | 192 |
| Startup/repair | 23 | 23 |
| Timestamp histories | 6 starts × 2 completion modes | 12 |
| Shared behavior | 3 kinds × 2 attachment orders × 3 running configurations | 18 |
| Callbacks | 2 phases × 8 actions | 16 |
| Subscriptions | 8 | 8 |
| Threshold neighbors | 8 fields × 3 adjacent floats × 2 signs | 48 |
| Contraction bounds | 4 radii × 3 decelerations | 12 |
| Retained histories | 9 | 9 |
| Total per culture | Sum | 1869 |

Four cultures give `1869 × 4 = 7476`; storage factoring adds only the final table row. The finite and nonfinite setter cross product is unchanged.

Run's lossless encoding is `rpf-public-observation-object-dag-v1`. A scenario's `observation.result` is either a primitive/null or a reference object exactly `{ "$snapshot": N }`. The final table row's direct `observation.result` contains `encoding`, `scenarioCount`, `indexBase: 1`, `referenceProperty: "$snapshot"`, `snapshotCount` and `entries`. Entry N is `entries[N - 1]`. Recursively expand reference objects using that table, preserve array order and primitive values, and recursively expand ordinary object properties. Entries are assigned in deterministic first-encounter, child-before-parent order; every nested reference points to a lower ID. The table is per Run invocation, never static/shared across Availability or later invocations. Identity numbers inside observations retain their original per-Trace scope and are unrelated to snapshot IDs. Structural equality of JSON never asserts actor/value reference identity; all original explicit identity fields remain present after expansion.

All row-level `observation.error` values stay direct and complete. Nested `error` objects retain all nine recursively typed diagnostic fields inline and unchanged inside their snapshot entry; they are not reduced to an error class or omitted from review. Reviewers must expand Run observations before interpreting their calls/events/errors. Expansion reproduces each originally captured value, including every repeated retained-args reading. No comparison projection, expectation generation, product-derived learning, compression of numeric precision or synthetic genuine value is involved.

The independently written BCL-only C# `Decoder/Program.cs` does not reference the caller, actor, product, guidance or expected values. It checks the exact encoding version, counts, unique IDs, table-last position, exact reference-marker shape, positive integral snapshot IDs, in-range/backwards references, duplicate property names and JSON nesting bounds. It streams the reconstructed 7476 inline scenario rows through `Utf8JsonWriter` to a fresh `CreateNew` output file; it does not embed that expanded result into another host string. The encoding record is storage metadata, not an API test case or parity waiver. The capture script froze and guarded the decoder source files as they existed for the original capture, without building or running the decoder during capture. The later index-materialization optimization is a separate decoder source revision outside that frozen capture; its source hash and timestamp must be recorded in a separate receipt, and it does not alter the original capture's frozen-source receipt.

After root has retained and reviewed the fresh original capture, root can build/run this decoder independently:

```sh
dotnet run --project validation/InertiaProcessorParityV454/Decoder/Decoder.csproj -c Release -- /tmp/rpf-inertia-processor-v466-genuine-001/genuine-full.raw.json /tmp/rpf-inertia-processor-v466-genuine-001/genuine-full.expanded.inline.json
```

Root retains the encoded raw host envelope, all original bindings/diagnostics and the separate expanded file; decoder output supplements original evidence. The lossless round-trip contract is JSON value equality of the expanded scenario array with the original inline captures: property values/types, array order, row IDs, numerical bit/text/classification fields, explicit reference-identity fields and all nine diagnostic fields remain unchanged. JSON whitespace/escaping choices need not match the prior serialized byte representation. This contract is source design, not a claimed executed round-trip test.

Future genuine and candidate snapshot IDs may differ solely because a diagnostic stack string differs. Decode each side independently before applying any explicitly reviewed recursive stack-only projection to the nine-field diagnostics, and then compare the expanded typed public observations. Never compare snapshot IDs or table order as API values. Root must validate and pin original genuine observations before any product replay or projection; storage factoring provides no exception to that rule.

Both entry points enforce a deterministic maximum of 15000000 UTF-8 bytes for the entire inner JSON result before returning it to the unchanged host, which still serializes `.result` as a string. Exceeding the budget throws an explicit `V466 inner JSON UTF-8 byte budget exceeded` diagnostic containing actual and maximum byte counts. Output is never truncated or sampled to meet the budget. Root alone establishes whether the fresh runtime corpus satisfies this bound; source preparation does not claim a measured size.

Each of invariant, en-US, fr-FR and tr-TR current/current-UI culture pairs contains these finite, explicit scenario families:

- All constructor defaults, repeated getter identity, distinct independent behavior instances, and the public static readonly ManipulationVelocities2D.Zero field.
- Every origin and all 13 attached behavior scalar setters across stopped/running/completed state, using 27 finite IEEE bit patterns plus six infinity/NaN patterns. Finite inputs retain both zero signs, signed subnormals/normals, adjacent floats around one, fractions, signed ordinary velocities and near/max finite extremes. Repeated writes and later Process/Complete capture validation order, post-throw storage, deceleration/target mutual resets and cached trajectories.
- Each behavior replaced with the same/different/null reference, typed SetParameters dispatch and null dispatch in all three processor states; detached mutation and subsequent real processing remain observable.
- X-only, Y-only, diagonal, mixed signs, rotation, expansion, contraction and combined trajectories, each using target/deceleration modes, starts 0/1000000/-1000000 and velocities 0/1/-1/2.5. Equal/one-tick/neighbor-boundary/mid/end/overshoot timestamps expose first-start zero velocity identity, previous-timestamp velocity lag, independent dimension completion and cumulative versus incremental scale.
- Startup defaults/null behaviors, missing velocity/targets, asymmetric and unequal expansion, signed zeros, target zero and overlapping invalid dimensions. Failed startup is retried after typed public repair, at equal or later timestamps, preserving validation ordering and timestamp initialization effects.
- Signed Int64 extreme starts, repeat/decrease/advance, max/min wrap, accepted sub-2^63 differences with total elapsed overflow, forced completion and post-completion ignored timestamps. Tick input values are exact signed decimal/hex Int64, with a separate IEEE double milliseconds representation.
- Shared behavior objects attached to two processors in both subscription orders, with zero/one/two running actors, subsequent mutations, detachment and public continuation.
- Delta and Completed once-guarded callbacks throw distinct sentinel exceptions, reenter Process/Complete, set origins, replace/mutate behavior, add/remove subscriptions. Nested call/event order, before/during/after IsRunning, exception survival and final outer state are retained. Eight event subscription configurations exercise none/either/both, duplicates, one removal, absent removal and ordered additional handlers.
- Adjacent finite floats around source-derived epsilon thresholds, target and deceleration resets, contracting radii 1/1.5/2/10 and equal/crossed lower bounds. Histories retain events across later processing/completion/restarts, with immediate, delayed and mixed first velocity getters. These are input choices, not inferred expected values.

Every public call records an index, exact supplied timestamp, complete before/after processor and attached behavior getters, return or recursively typed exception, associated event range, and repeated readings of retained args. Events retain order, handler identity, sender equality, during-callback state, args/value/velocity object identities, all seven delta floats, all five velocity getters, origins, cumulative/total objects and repeated getter reference equality. Retained args are reread after later calls and final completion/reset. The inertia eager velocity path is exercised without altering the shared class's lazy path; delayed and mixed first getter timing is explicit.

Every float has raw lowercase eight-digit IEEE bits, invariant round-trip text and classification; doubles retain all sixteen raw hex digits. No JSON numeric NaN/infinity or rounded tolerance is used. Exceptions recursively preserve exactly type, message, hresult, parameter, typed actualValue, stack, inner, loaderExceptions and aggregateExceptions. Raw culture-sensitive messages and stacks remain original evidence. A future comparison may remove only recursively named stack fields through an explicit reviewed projection; changing messages/parameters/value types/bits or learning expectations from RPF is forbidden.

Direct unchanged-byte replay after root freezing:

```sh
dotnet /tmp/rpf-inertia-processor-v466-genuine-001/frozen-host/CallerHost.dll /tmp/rpf-inertia-processor-v466-genuine-001/frozen-runtime/System.Windows.Input.Manipulations.dll /tmp/rpf-inertia-processor-v466-genuine-001/frozen-caller/InertiaProcessorReferenceCaller.dll Availability genuine
dotnet /tmp/rpf-inertia-processor-v466-genuine-001/frozen-host/CallerHost.dll /tmp/rpf-inertia-processor-v466-genuine-001/frozen-runtime/System.Windows.Input.Manipulations.dll /tmp/rpf-inertia-processor-v466-genuine-001/frozen-caller/InertiaProcessorReferenceCaller.dll Run genuine
```

Root must pin reviewed genuine output before candidate replay. Future RPF replay changes only actor path and origin product, reusing the exact genuine-reference-built caller/host. This capsule does not execute or accept candidate parity, strict metadata, multi-TFM/package consumers, regression or coverage requirements.
