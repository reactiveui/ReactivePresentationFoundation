# Source provenance and reductions

The primary source is the retained unmodified MIT dotnet/wpf v10.0.0 guidance under `validation/InertiaProcessorScopeV440/Guidance`. The eleven input files are InertiaProcessor2D.cs, InertiaParameters2D.cs, the three behavior files, DoubleUtil.cs, VectorD.cs, Validations.cs, Exceptions.cs, Strings.resx, and DOTNET-WPF-LICENSE.txt. Original archive: `validation/TextBufferParityV341/Guidance/wpf-v10.0.0.tar.gz`, SHA256 `6eaf366fa852f131b55e5efeea3731c2e4f6c8dbfa688431e8203b955f694b5d`. Upstream URL: https://github.com/dotnet/wpf/archive/refs/tags/v10.0.0.tar.gz. The archive source prefix and origin are documented by V440. No binaries were inspected to prepare this implementation.

The existing five product files are the exact source baseline for the supplemental diff, preserving their accepted signed-zero/equality/validation behavior and existing attribution. `INPUTS.sha256` pins those originals, all eleven V440 guidance files, the V440 contract inputs, and the five V439 shared type guidance files. The checked-in draft header retains .NET Foundation MIT attribution; `DOTNET-WPF-LICENSE.txt` is copied unchanged. Shared V451 types are consumed once at integration and remain their owner's separate deliverable.

## Source-to-draft mapping

| Upstream source element | Draft implementation |
| --- | --- |
| Processor properties/events/public methods | Same canonical API, explicit state and subscription logic. |
| SetInitialTimestamp/Reset/Process | Process and Reset preserve sentinel and post-callback update ordering. |
| GetBehavior and three changed handlers | Three concrete null-coalescing default behavior constructions and cached-setting updates. |
| Prepare plus ExtrapolationState constructor | Private ExtrapolationState constructor performs the same double calculations. |
| GetExtrapolatedValueAndUpdateState | ExtrapolationState.Advance, retaining Skip/Stop handling and commit-before-event behavior. |
| GetExtrapolatedValue | Exact arithmetic expression in Advance. |
| GetVelocities | Eager four-float constructor with previous-successful-timestamp calculation. |
| GetIncrementalDelta/GetCumulativeDelta | Inline delta construction and Cumulative helper. |
| DoubleUtil.IsZero, VectorD.Length | Private IsZero and GetAbsoluteVector using the exact epsilon and norm expression. |
| Quartet ProtectedChangeProperty | Existing accepted equality guards followed by storage/resets and direct NotifyChanged. |
| Quartet CheckValid | Internal startup validation in each existing behavior draft. |
| Exception/resource helpers | Existing finite/radius validation and focused used factories/literal canonical messages. |

## Unobservable generality removed before the executable denominator is frozen

1. **General geometry:** inertia consumes only two components and Euclidean length. GetAbsoluteVector computes those exact operations using scalar doubles. VectorD equality, conversions, formatting, arithmetic unrelated to the norm, and their branches are absent. No public processor accepts or returns VectorD.
2. **General bounds:** no public inertia setting writes a min/max bound. Translation and rotation remain unbounded; expansion alone has lower bound one and no finite upper bound. A copied bool on each trajectory selects only that actual lower bound. The original maximum-bound comparison can never succeed with +Infinity; the original minimum test for unbounded coordinates can never succeed with -Infinity. NaN comparisons remain false. No public behavior can request a removed bound configuration.
3. **Initial-state cloning:** the trajectory copies every scalar it consumes. The original clone also copied configurable min/max fields that this specialization replaces with a fixed bool. No user callback runs during construction, and later public mutations cannot mutate the scalar snapshot. Thus removing MemberwiseClone does not expose live initial settings.
4. **Unused scale field:** the original private initialScale starts at one and is never assigned again. The draft retains scale computations with that constant value; no public API can change it.
5. **Defensive state branches:** GetVelocities is private and invoked only while constructing args before invoking a user handler, immediately after entering Running or Completing. The original fallback for other processor states is unreachable at either call site, so it is omitted. The independently reachable negative previous-minus-initial sentinel branch remains. ProcessorState is private and assigned only its four declared values, so an invalid-enum default branch is absent.
6. **Impossible null after defaulting:** each null behavior is replaced by a freshly constructed concrete default before reading initial values. The upstream expansion handler's extra `behavior == null` ternaries can never select null; they are omitted. Public null getter behavior is retained.
7. **Unsupported parameter subtype:** InertiaParameters2D has an internal constructor; its only product subclasses are the three sealed behaviors. Ordinary external public calls can supply only null or those three concrete types. Null is rejected first, translation/rotation dispatch explicitly, and the remaining valid public input is expansion. The upstream debug-only unsupported-subtype fallback is absent. No externally constructible subtype, reflection, uninitialized object, or friend-only internal probe is in the public contract.
8. **Debugging:** assertions, trace accumulation, diagnostic ToString overrides, and impossible diagnostics-only dimensions are omitted. No validation or observable exception is replaced by an assertion.
9. **General validation/exception infrastructure:** only actually used validation and canonical message forms are compiled. The original generic property-name classifier is unnecessary because each real call site already knows its parameter: property validation uses `value`, timestamp validation uses `timestamp`. Exception interpolation arguments are fixed strings, so replacing general resource formatting with focused interpolation/literals preserves culture-dependent behavior of the actual inputs; ArgumentOutOfRangeException retains the supplied typed value for its standard culture-sensitive Message rendering.

No reachable timestamp/state/rounding/boundary check was suppressed or removed for coverage. No coverage attributes, exclusions, test-only public hooks, fake publishers, or generalized unused helpers are present.
