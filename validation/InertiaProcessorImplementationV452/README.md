# InertiaProcessor2D implementation draft V452

SOURCE ONLY. This capsule prepares a real C# inertia processor and narrow supplements to the five existing inertia source files. Nothing was promoted into `src`, compiled, executed, tested, packaged, or committed. No Python, Node, decompilation, private runtime inspection, fake event publishers, or coverage exclusions were used. The root remains the sole executor after independent genuine public oracle preparation. This draft establishes neither runtime parity nor measured coverage nor analyzer acceptance.

## Exact proposed product sources

All paths below are relative to `ProductDraft/src/RPF.Input.Manipulations/`:

| File | Proposed change |
| --- | --- |
| `InertiaProcessor2D.cs` | One new public class, the complete four-dimension kinematics and state machine, and private nested state/value types. |
| `InertiaParameters2D.cs` | Existing source plus internal Changed event and notification method. |
| `InertiaTranslationBehavior2D.cs` | Existing setters plus post-storage notification; internal startup CheckValid. |
| `InertiaRotationBehavior2D.cs` | Existing setters plus post-storage notification; internal startup CheckValid. |
| `InertiaExpansionBehavior2D.cs` | Existing setters plus post-storage notification; internal ordered proportionality/target checks. |
| `InertiaValidation.cs` | Existing accepted validation unchanged; three focused exception factories for the processor integration. |

`supplemental.patch` is the narrow source diff for the existing five files. The new processor is provided in full separately. Compile neither these replacements together with their original copies nor any guidance files. Existing project, owner identity, four portable TFMs, MIT license/NOTICE packaging, and BCL-only dependencies remain the integration destination.

The only missing product dependencies are the actual shared V451 classes in `validation/ManipulationSharedImplementationV451/ProductDraft`: `ManipulationDelta2D`, `ManipulationVelocities2D`, `Manipulation2DDeltaEventArgs`, and `Manipulation2DCompletedEventArgs`. Inertia requires 43 shared declaration rows; V451 also owns the four StartedEventArgs rows for the manipulation processor. No shared source is duplicated here. Required internal constructor signatures are seven floats for delta; four eager floats for velocities; `(float, float, velocities, delta, cumulative)` for delta args; `(float, float, velocities, total)` for completed args. The public `ManipulationVelocities2D.Zero` field is used for the uninitialized timestamp sentinel. V451 confirmed these exact constructor shapes before handoff.

No dependency on ManipulationProcessor2D, ManipulationSequence, PointF, VectorF, VectorD, DoubleUtil, shared general Validations/Exceptions, resources, UI/native code, or Rust is introduced. The exact upstream timestamp conversion constant is private locally: 10000 ticks per millisecond.

## Canonical public contract

`Contract/inertia-processor-reference.jsonl` and `Contract/member-rows.md` are byte copies of the V440 canonical inputs. They pin all **27 declaration rows**: one constructor, two event declarations, eighteen method declarations including accessors, and six property declarations. The class is public, nonsealed, nonabstract, derives directly from Object, has no interfaces/generic parameters, and has `Public, BeforeFieldInit` flags. All declared public rows are instance members. No public diagnostics, state enum, helpers, additional overloads, or constructors were added.

| Public source shape | Canonical rows |
| --- | ---: |
| `InertiaProcessor2D()` | 1 |
| `InitialOriginX`, `InitialOriginY`: float get/set | 6 |
| `IsRunning`: bool get | 2 |
| `TranslationBehavior`, `RotationBehavior`, `ExpansionBehavior`: typed get/set | 9 |
| `Delta`, `Completed`: canonical EventHandler event types | 6 |
| `Process(long timestamp)`, `Complete(long timestamp)`, `SetParameters(InertiaParameters2D parameters)` | 3 |

Ordinary methods retain `Public, HideBySig`; accessors add `SpecialName`; the constructor adds `SpecialName, RTSpecialName`; properties/events have flags None. All parameter flags are None; no defaults. Accessor parameters are `value`, processing parameters `timestamp`, and dispatch parameter `parameters`. `SetParameters` retains EditorBrowsable(Never). The accepted quartet's 42 rows are unchanged by the supplements. The copied owner input pins assembly name `System.Windows.Input.Manipulations`, version `10.0.0.0`, and ECMA public key/token. Strict emitted PE metadata verification remains a root gate, including raw flags, declaring type, owner scopes, and attributes.

## Preserved state and numeric behavior

Construction installs subscribed default behavior instances, origins zero, radius one, no supplied velocity/targets. Null installed references remain publicly null while callbacks obtain internal defaults. Replacing a distinct behavior unsubscribes the old object, resets even a running processor, installs/subscribes the new object, and refreshes cached settings. Same-reference replacement does nothing.

Every existing behavior setter still validates before its exact numeric equality guard. Equal assignments retain stored bits and do not notify. Successful unequal assignments store the new field and all mutually exclusive NaN resets before notifying. A running attached processor throws from the callback before updating its cache. Multicast Changed invocation retains subscription order and stops at the first thrown callback; storage remains changed. Invalid values do not store/reset/notify. Initial-origin setters check Running before validating the value; accepted origin writes always reset, including equal values.

Startup validation is translation, expansion, rotation, then timestamp setup and preparation. Expansion checks missing both velocities, exact X/Y velocity equality, exact target equality when both targets exist, then required target/deceleration. A single specified expansion velocity fails proportionality first. Missing motion settings/no supplied velocities are InvalidOperationException; proportionality is NotSupportedException. Running-change messages, finite-value messages and parameter names, and timestamp exception ActualValue preserve the canonical source forms.

The initial and previous timestamp sentinel behavior is retained, including a fresh timestamp zero producing the shared Zero velocity instance. Timestamp subtraction is unchecked. Validation failures before preparation leave the timestamp untouched; failed preparation can retain a newly selected initial timestamp. Subsequent acceptance compares against the previous successful timestamp. Completing/Completed ignore further timestamps. Accepted total elapsed overflow forces completion at long.MaxValue elapsed.

All trajectories calculate in double and cast once into public values. The exact epsilon is 2.2204460492503131e-016. Translation magnitudes project via sqrt(x*x+y*y), preserving zero/NaN component handling. Millisecond-to-tick conversion precedes velocity/deceleration threshold decisions. Target displacement, zero target, finite/infinite duration, negative motion, skipped/stopped dimensions, and proportional radius clamp behavior retain original operation ordering. Expansion clamps only when the extrapolated radius is strictly below one; sampling exactly radius one does not force an early stop. Float outputs may overflow normally.

Dimensions advance before events. Completed sets Completing before invoking handlers and emits no terminal Delta. Velocity reads use the previous successful timestamp but the newly advanced per-dimension state, so stopped dimensions report zero while forced completion can retain nonzero motion. Eager velocity construction ensures retained args stay stable. Callback exceptions propagate without the outer timestamp/final-state update: Delta leaves Running, Completed leaves Completing. Callback resets/reentrant calls retain their observable interaction with the outer frame; no new reentrancy guard or rollback is introduced.

## Review and remaining gates

`SOURCE-PROVENANCE.md` documents guidance and each removed unobservable generality. `PUBLIC-BRANCH-PLAN.md` identifies public inputs/events that exercise the executable branches. All six proposed executable product files, plus joint V451/V453 shared files as integrated, belong in the real coverage denominator. The required gate remains at least 98% whole-new-product line coverage and at least 98% branch coverage, with changed existing files included as required. This is a reachability-oriented implementation and plan, not a measurement or waiver.

Root must first produce genuine public event observations with the independently frozen caller, then compare candidate traces/raw float bits/exception timing, verify all canonical rows and strict metadata, run accepted quartet regressions, satisfy repository analyzers, build/package the four TFMs, test fresh SDK/package consumers, and inspect raw whole-source coverage. Do not promote on source reasoning alone. Input and capsule hashes are recorded separately; manifests intentionally do not hash themselves.
