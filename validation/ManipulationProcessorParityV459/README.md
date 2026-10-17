# ManipulationProcessor2D genuine public oracle preparation (V459)

This capsule is source preparation only. This V475 revision performs no build, runtime execution, test, Git operation, product edit, measured parity or measured coverage. The root executor owns every later execution and promotion decision. No expected rows or golden outputs are present.

The typed caller uses only genuine public `System.Windows.Input.Manipulations` constructors, settings, events, `ProcessManipulators`, `CompleteManipulation`, `SetParameters`, real `Manipulator2D` values and real public `IEnumerable<Manipulator2D>` implementations. Event args/value instances come exclusively from actual public processor events or public `ManipulationVelocities2D.Zero`. The only reflection in the consumer enumerates public declared metadata; it never constructs args or touches private/internal helpers. Guidance and drafts are never compile inputs.

## Frozen owner and independent source scope

The compile reference is the V134 reference capture, byte identical to `Microsoft.WindowsDesktop.App.Ref` **10.0.13**, SHA256 `fa0996b72be0c7f2359f4e44105cef4fc8254d65c1360bb9f53052440d5b9c55`. Its canonical owner is `System.Windows.Input.Manipulations`, version `10.0.0.0`, token `b77a5c561934e089`, reference MVID `c4eb0d5c-5d47-4445-86f6-fef64862042f`. The unchanged V439 six-type declaration record and exact text retain all **23 processor rows and 47 shared rows**, including parameter names/flags, attributes, type flags and relationships; the public runtime row-count check is only an availability aid, not a substitute for exact metadata comparison.

The genuine runtime is the existing `artifacts/resource-reference-exception/oracle` closure, from `microsoft.windowsdesktop.app.runtime.win-x64.10.0.12.nupkg`. Its Input owner SHA256 is `f5382c746f519157a90306b0dac265bf6c00179c4f3117ff9b76c35556c574e7`. Ref 10.0.13 versus runtime 10.0.12 is an explicit retained distinction. Capture checks the package-extracted Input bytes against the selected runtime, pins input sources, rejects reference actors, and records the complete isolated binding closure, PDB source checksums and PE identities. The actor context permits only actor-directory dependencies and installed BCL resolution, never fallback to default WPF/RPF owners.

The unchanged public MIT upstream source is reused at `validation/ManipulationProcessorScopeV439/Guidance`, including the actual 1,587-line upstream sequence. `Guidance/source-provenance.tsv` paths refer to that V439 directory, not duplicate files in this capsule. The retained archive and upstream license are pinned. V453's eight-file real implementation adaptation and V451's five shared types are hashed as source-review inputs only. Their values are never evaluated to learn genuine expectations.

## Availability and capture lifecycle

Root executes from the repository root, choosing a fresh absolute destination:

```sh
bash validation/ManipulationProcessorParityV459/capture-genuine.sh /tmp/manipulation-processor-v475-genuine-001 Availability
bash validation/ManipulationProcessorParityV459/capture-full.sh /tmp/manipulation-processor-v475-genuine-001
```

Availability is separately retained before Run. Two independent checks require all six public metadata surfaces and typed use of both constructors, all settings and accessors, all event add/remove accessors, all three operations, actual Started/Delta/Completed callbacks, every shared getter and Zero. Errors in either check block Run. The host repeats availability against the same frozen caller/runtime before each Run. `capture-genuine.sh ... Full` also supports immediate full capture after successful availability with the same closure.

Retain original stdout, stderr, exit statuses, nested nine-field diagnostics and binding identities on failure. A genuine platform/loader/runtime failure is a HOLD observation, never grounds to substitute guidance, create invented expected behavior, suppress a scenario, or accept RPF output. Fresh captures preserve originals. Full capture never rebuilds; before/after hashes and exhaustive manifests guard frozen artifacts and sources even after failure.

## Bounded public matrix

The Run source defines **4,128 outer rows**, 1,032 per invariant/en-US/fr-FR/tr-TR culture. Suboperations and callbacks are ordered within each row. The finite corpus has exactly 26 explicit Single bit patterns plus six nonfinite/payload patterns; dimensions are paired and varied individually, avoiding a Cartesian explosion.

| Family | Rows per culture | Public observations |
| --- | ---: | --- |
| Constructors | 80 | Both overloads; 16 masks plus -1/16/extreme invalid masks; null/default/partial/complete pivots |
| Float writes/positions | 384 | Idle and active minimum radius, pivot X/Y/radius, manipulator X/Y; rejected-write settings and later recovery |
| Mask mutation | 40 | Idle/active valid and invalid masks followed by real updates |
| Parameter dispatch | 8 | Null, null pivot, direct pivot, SetParameters, reference identity and live pivot mutation/replacement |
| Trajectories | 208 | All 16 masks, translation axes, expansion/contraction, rotation/repeated quadrant crossings, coincident contacts, zero vectors, single-contact pivot cases |
| History | 36 | >5 moving samples, seven stop markers, 0/1/9999/10000/10001 ticks, 199/200/201 ms, deferred getter reads |
| Timestamp ordering | 24 | Equal, negative, decreasing, extreme and wrapping timestamps, idle/completed calls, repeated completion |
| Membership | 12 | Add/remove/re-add ordered IDs, reversed enumeration, replacement, duplicates of new/existing IDs, extreme IDs |
| Callbacks | 42 | Started/Delta/Completed throw, bounded reentrant Complete/Process, pivot/mask mutation, subscribe/unsubscribe; immediate/deferred modes |
| Enumerables | 26 | Null/empty/array/list/duplicates; logged GetEnumerator/MoveNext/Current/Dispose; throws before/after first update; body+Dispose precedence; live mutation |
| Radius/smoothing thresholds | 44 | Float neighbors near20; 40/100/199/200/201 and max finite; short and long frames; radius/mask changes; pivot radius |
| Finite numerical extremes | 104 | Every finite input pattern; opposite-sign overflow, collapse/expand, zero/subnormal scales, extreme translations/angles |
| Subscriptions | 8 | No handlers, duplicate handlers, remove-present/absent/null accessors, restart |
| Deferred first reads | 16 | Four getter orders and first full reads immediately/after later motion/after completion/after reset and new motion |

Each operation logs exact timestamp, explicit input bits, ordered contact IDs, start/end settings, nested argument/value state, callback order and sender identity. Identity numbers are local deterministic reference observations, never runtime hashes. Custom enumerables are consumed only by the processor; the caller never pre-enumerates them. Iterator side effects, disposal and exception identity are logged in the same ordered journal. Fault rows continue with subsequent public calls to reveal partial state and recovery behavior.

All origins, seven delta/cumulative/total components and five velocities are recorded as exact Single bits and invariant strings. Repeated getter reads and stable references are recorded. Geometry capture obtains the public velocity object without evaluating its float getters. Four modes read no components, all components, only linear components, or angular/expansion components inside callbacks. Dedicated deferred cases hold actual args through later motion, completion and new sequences before the first full read, including partial-cache cases. Zero is read repeatedly with reference stability checks. No wall clocks, random values or timing waits are used.

## Later root gates

Only the original successful genuine capture may become a pinned golden. The candidate must run the identical frozen public caller; never derive expected values from RPF. Preserve raw stacks in the nine-field diagnostics. For semantic equality classify actor-specific stack frames/paths as provenance explicitly; compare all remaining diagnostic fields, sentinel identities, event order, settings, public references and every float bit exactly. Do not introduce numeric tolerances or normalize signed zeros/NaN bits silently. A genuine runtime error remains an observed error, including its original status/raw data.

Exact metadata comparison must use the full frozen records, not row counts. Later measured coverage must include every new/changed processor facade, sequence/nested type, V451 shared/Lazy file, integrated pivot/base/enum and actual geometry/validation dependency in full; target at least 98% lines and 98% branches. This matrix is a source-guided starting point, not a claim that those thresholds are achieved. Extend only with genuine public observations; no private hooks, fabricated internal objects, exclusion filters or deleted failing rows. Actual actor, all target frameworks, signing/owner/package delivery and regression closure remain root-owned later gates.

## V475 lossless bounded storage preparation

The original `/tmp/manipulation-processor-v470-genuine-001` closure is preserved unchanged: genuine Availability passed, but full host serialization failed at CallerHost/Program.cs line 74 with JSON value length 289681701. That failure remains original evidence; it is not a successful full oracle. Root owns fresh execution at `/tmp/manipulation-processor-v475-genuine-001`; this source revision claims no measured output size or successful runtime capture.

Run retains all 4,128 scenario IDs, order, inputs, event/getter timing, repeated retained reads, explicit reference identities, numeric bits/text, and nine-field diagnostics. It appends exactly one storage record with ID `corpus/immutable-snapshots`. Availability remains two inline rows. The original flat scenario shape `{ id, result, error }` is preserved after decoding. The host and its string-valued `.result` envelope are unchanged.

This adapts the InertiaProcessorParityV454 V466 immutable object DAG storage technique. Every Rows.Add serializes its completed observation immediately, including the nested constructor Rows, before any subsequent scenario runs. Mutable journals and enumerable logs therefore become immutable JSON snapshots, never retained live list references. Serialization observes the already captured anonymous-object values and adds no actor getter reads. A per-Run table interns structurally equal JSON objects in deterministic child-before-parent order. A reference has exactly `{ "$snapshot": N }`, with positive one-based N; entry N is `entries[N - 1]`, and its nested references point strictly backwards. Arrays retain order; primitive JSON values remain exact. Explicit actor reference identity fields are unchanged and unrelated to table indices. No storage table is shared across invocations.

The final record's direct result has `encoding: "rpf-public-observation-object-dag-v1"`, `scenarioCount: 4128`, `indexBase: 1`, `referenceProperty: "$snapshot"`, `snapshotCount`, and `entries`; its error is null. Scenario errors remain direct and complete. Nested `error` values retain all nine diagnostic fields inline in their containing entry. No stack or diagnostic field is projected during capture/storage. Both entry points reject an entire inner JSON result exceeding 15000000 UTF-8 bytes before returning it to CallerHost, with an explicit V475 actual/maximum byte diagnostic. No truncation, scenario omission, tolerance, expected-value generation, or product-derived value is used.

The BCL-only independent `Decoder/Program.cs` has no actor, caller, product, guidance, or expected-value dependency. It validates the exact table version, final position and counts, unique scenario IDs, exact marker shape, positive integral references, backward/in-range references, duplicate property names and nesting bounds before streaming 4,128 reconstructed inline rows to a fresh CreateNew file. Capture freezes, hashes and guards both decoder source files with the other source inputs; it does not build or execute the decoder. After root retains and reviews the fresh original capture, root can independently execute:

```sh
dotnet run --project validation/ManipulationProcessorParityV459/Decoder/Decoder.csproj -c Release -- /tmp/manipulation-processor-v475-genuine-001/genuine-full.raw.json /tmp/manipulation-processor-v475-genuine-001/genuine-full.expanded.inline.json
```

Retain the original encoded raw host envelope, bindings, diagnostics and separate expanded file. Expansion must reproduce JSON value equality of every scenario with its immutable captured observation, including types, array order, IDs, exact numerical strings/bits, explicit identities and recursively typed exceptions. Whitespace and escaping are storage choices. This is a source contract, not a claimed measured round-trip result.

Decode genuine and candidate independently BEFORE any explicitly reviewed typed diagnostic stack-only projection. Stack differences may change storage IDs or table order; neither is an API value. Compare expanded typed observations, preserving every non-stack diagnostic field and every public observation. Root must review and pin genuine evidence before any candidate replay; this encoding does not accept parity or normalize expectations.
