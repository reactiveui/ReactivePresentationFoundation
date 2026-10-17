# Manipulation processor implementation draft (V453)

Source-only draft, outside product source and project wiring. No build, test, runtime probe, oracle, metadata execution, coverage run, Git, Python or Node operation was performed. This draft provides a real managed manipulation processor and its complete lifecycle/numerical sequence, ready for the root's later genuine validation. Source inspection does not establish executable parity or the required coverage result.

## Pinned declaration and licensing

`reference-declarations.jsonl` is the unchanged complete processor record from V439, itself extracted from the full V134 reference declaration capture. `exact-contract.txt` is a readable derivative. The owner is `System.Windows.Input.Manipulations`, version `10.0.0.0`, reference MVID `c4eb0d5c-5d47-4445-86f6-fef64862042f`. The authoritative type is public, nonabstract, nonsealed, `Public, BeforeFieldInit`, with no public interface/generic rows. Its 23 public rows are two constructors, three ordinary methods, three properties with six accessors, and three events with six accessors. No public member, parameter flag/default, public interface, constructor, virtual member or static constructor is added.

The algorithm is adapted from public MIT dotnet/wpf `v10.0.0`, <https://github.com/dotnet/wpf/tree/v10.0.0>. The retained archive `validation/TextBufferParityV341/Guidance/wpf-v10.0.0.tar.gz` has SHA256 `6eaf366fa852f131b55e5efeea3731c2e4f6c8dbfa688431e8203b955f694b5d`. All 20 unchanged V439 capsule files are pinned in `SOURCE-SHA256SUMS`; `source-provenance.tsv` retains their archive-member mapping. `LICENSE.TXT` is the unchanged upstream MIT license. Draft sources retain the .NET Foundation license notices; three integration copies retain the existing repository notices as well.

`INPUT-SHA256SUMS` also pins the exact processor declarations, frozen owner, complete V439 declaration scope, current three product files used only as integration-copy inputs, and the five V451 shared definitions. Hash paths in those input manifests are relative to the repository root. `SHA256SUMS` freezes this draft's own files, with paths relative to this directory.

## Compilation boundary and real dependencies

There is deliberately no draft project and no product promotion. A later root-owned integration must include these definitions in the same real assembly:

| Draft file | Real responsibility/dependency |
| --- | --- |
| `Draft/ManipulationProcessor2D.cs` | Real 23-row facade; owns live settings/current sequence and forwards original event callbacks; BCL collections, attributes and `ArgumentNullException.ThrowIfNull` |
| `Draft/ManipulationSequence.cs` | Cohesive adaptation of the 1,587-line upstream state machine, history, smoothing, transforms and deferred velocities; all nested implementation types remain in scope |
| `Draft/PointF.cs`, `Draft/VectorF.cs` | Only float geometry actually called by the real sequence; BCL Math |
| `Draft/ManipulationProcessorValidation.cs` | Reachable finite/nonnegative radius, invalid enum, invalid timestamp exceptions using exact English resource text/current-culture formatting |
| `Draft/ManipulationParameters2D.cs` | Replacement copy of current base; restores internal abstract `Set(ManipulationProcessor2D)` |
| `Draft/ManipulationPivot2D.cs` | Replacement copy of current pivot; restores internal `HasPosition` and override `Set`, storing `processor.Pivot = this` |
| `Draft/Manipulations2D.cs` | Replacement copy of current enum plus real internal `IsValid`, `CheckValue`, `SupportsAny` helpers |
| Existing `src/RPF.Input.Manipulations/Manipulator2D.cs` | Accepted real public input struct, referenced without a duplicate |
| V451 `ProductDraft/Manipulation2DStartedEventArgs.cs`, `Manipulation2DDeltaEventArgs.cs`, `Manipulation2DCompletedEventArgs.cs`, `ManipulationDelta2D.cs`, `ManipulationVelocities2D.cs` | Single shared five-type definition set (47 rows); actual internal constructors and colocated source-local `Lazy<T>` |

The three replacement copies are alternatives to the corresponding product definitions, not additional compile items alongside them. Their public declarations are unchanged. The base suppression justification now accurately says “without public abstract members”; the added abstract member is internal. Current pivot coordinate/radius validation bodies and enum constants are unchanged. No actual `src` file was edited.

The sequence genuinely calls internal Started `(float,float)`, Delta `(float,float,velocities,delta,cumulative)`, Completed `(float,float,velocities,total)`, seven-float delta, and four-`Func<float>` velocity constructors. V451 supplies these exact internal APIs. Four delegates bind to this sequence's current history; constructing an event does not evaluate them. Expansion X/Y share one lazy cell. Successfully read components retain their value, while unread components still observe the sequence at first access. No eager velocity snapshot, `System.Lazy<T>`, fake constructor or test hook is introduced.

There is no native, COM, P/Invoke, WindowsBase, PresentationCore, inertia processor, external geometry, resource-manager or generated SR dependency. Inertia may consume the real internal processor tick constant after integration; this draft needs no inertia implementation to manipulate inputs.

## Observable algorithm retained

The facade and sequence retain source operation ordering, `float` intermediate calculations, `double` angle/length accumulation and cast positions, dictionary enumeration, queue capacities/timing, smoothing artificial samples, wrapping and fallback arithmetic. In particular vector squares occur in float before square-root conversion; expansion casts the accumulated difference before division. Float overflow, NaN propagation, signed zeros and saturation are not rewritten into higher-precision or “cleaner” formulas.

Input uses the original single incremental `foreach`; new duplicate IDs are ignored only when adding to the map, while repeated existing IDs can overwrite a snapshot during extraction. Enumerator and callback exceptions propagate with source state changes intact. No duplicate validation, buffering, transactional rollback, catch/recovery, locking or reentrancy guard is added. The source callback attachment/detachment and the facade's unconditional post-completion null assignment remain in their original order, including reentrant consequences.

Timestamp validation retains `unchecked(timestamp - currentState.Timestamp) < 0`. Idle inputs accept arbitrary times, equal times remain legal, unchanged batches do not replace the current state timestamp, and completion adds no history sample. A first nonempty batch emits Started; subsequent updates/membership changes use Delta; removing the last manipulator completes without an extra Delta. Null/empty and unchanged batches retain genuine source behavior. Live pivot reference/replacement/mutation, axis filtering, single-touch damping, multi-touch radius thresholds and smoothing/history windows all use the original consumers.

## Bounded adaptation and whole-code gate

`SOURCE-ADAPTATIONS.md` identifies every nonmechanical reduction and its unobservability argument. DEBUG-only assertions/logging are omitted from the adaptation, matching upstream release behavior; no compiled branch is hidden with a preprocessor exclusion or coverage attribute. All actual remaining branches, including numerical fallback/saturation paths, belong to the denominator. There are no private reflection hooks, excluded compiled files, public stand-ins, made-up default bodies or stub processing methods.

Later validation must compare strict metadata for the processor, the five shared types and existing pivot/base/enum against the full frozen declarations, not just row counts. Run the same public caller on genuine Microsoft and candidate assemblies, capture ordered events/exceptions and every float bit pattern, and include iterative/throwing/reentrant enumeration and callbacks, duplicate IDs, overflow-wrap timestamps, all flags, live pivot changes, smoothing/history boundaries, and deferred getter order/timing. Recheck existing accepted Input cohorts.

The required coverage denominator includes every new/changed compiled file in full: all eight V453 files (including replacement pivot/base/enum), all five V451 files and its colocated Lazy helper, the genuine processor callers, and any other new/changed integration dependency. Target at least **98% lines and 98% branches** through genuine public paths, retaining machine-readable coverage and reviewing every uncovered span. Numerical extreme/fallback paths must be attempted through finite public manipulators and genuine comparison; no reachability assumption removes them. This source draft claims neither achieved coverage nor acceptance.
