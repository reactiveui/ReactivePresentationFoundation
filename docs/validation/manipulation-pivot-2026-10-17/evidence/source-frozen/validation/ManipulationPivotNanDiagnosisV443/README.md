# Pivot signaling-NaN diagnosis V443 — parity remains HOLD

Read-only inspection of the original V413 genuine capture and failed V442 replay localizes all 2,028 non-stack differences to the caller's `nan-payload` seed. There is no evidence supporting a product NaN-canonicalization change. Product source is unchanged. No build, test, target-runtime execution, Git command, Python or Node execution was performed for this diagnosis.

## Complete difference inventory

The retained comparison reports 1,476 ordered rows, 1,476 outer returns, zero outer throws, 1,444 ignored diagnostic stacks and **2,028 remaining differences**. Every difference is expected bits `7fc00001` versus actual bits `7f800001`. No other expected/actual pair occurs.

All 312 affected rows have `/pivot/set/{property}/nan-payload/{bits}` IDs: three target properties, 26 input patterns, four cultures. Each culture contributes 507 differences. No other row is affected. After removing only the leading numeric row index, these are the complete seven path groups:

| Path below `/observation/result` | Differences |
| --- | ---: |
| `/seed/after/properties/2/value/bits` | 312 |
| `/seed/steps/2/after/properties/2/value/bits` | 312 |
| `/seed/steps/2/assignment/result/properties/2/value/bits` | 312 |
| `/seed/steps/2/supplied/bits` | 312 |
| `/step/after/properties/2/value/bits` | 276 |
| `/step/assignment/result/properties/2/value/bits` | 192 |
| `/step/before/properties/2/value/bits` | 312 |

There are 36 rows with five differences, 84 with six and 192 with seven. This sums to 2,028. The varying counts reflect later assignments replacing the seed radius or failing; they are not additional failure classes. The first affected row, index 57, is `culture/invariant/pivot/set/X/nan-payload/00000000`.

This inventory groups the existing strict comparator output. It does not remove, normalize or forgive any non-stack observation. The comparison still fails.

## Why a setter canonicalization would be incorrect

The original genuine result itself supplies a counterexample: `culture/invariant/pivot/set/Radius/default/7f800001` reports **both supplied and stored bits `7f800001`**, matching the product. All 24 direct signaling cases over X/Y/Radius, default/finite seeds and four cultures have the same supplied and stored signaling bits on both actors. The original Radius `nan-payload-retention` history likewise retains the signaling bits at its explicit signaling input and through later rejected assignments.

The distinguishing input is the literal call in original `GenuineCaller/Calls.cs:217`:

```csharp
"nan-payload" => History(actor, [("X", F(0x7fc12345)), ("Y", F(0xffc00000)), ("Radius", F(0x7f800001))]),
```

`F` (line 251) uses `BitConverter.Int32BitsToSingle`. `History` (220–225) passes tuple values to `Step`. `Step` (227–231) captures its float parameter in a closure, calls `Set` by value, and independently serializes that captured parameter as `supplied`. `Set` (233–240) calls each public float setter by value. The actor receives neither a reference to the captured parameter nor the tuple source. Yet the **supplied** seed value differs in every affected row. A normal product setter cannot repair that captured caller value. Unconditionally quieting the setter would leave all 312 supplied mismatches and introduce failures in direct signaling cases that currently agree.

The source and observation evidence therefore place the discrepancy upstream of product storage, in the execution of the caller's constant seed construction/observation path. JIT constant folding or other compilation-mode behavior is a hypothesis to prove with disassembly, not an established runtime mechanism yet.

## Upstream numeric types rule out the proposed promotion

The retained MIT-licensed V401 guidance uses these exact types:

* `Validations.IsFiniteOrNaN(float value)` and `CheckFiniteOrNaN(float value, string paramName)`; the predicate uses `float.IsNaN` and `float.IsInfinity`.
* Pivot `CheckPivotRadius(float value, string paramName)` checks `!float.IsNaN(value) && (float.IsInfinity(value) || value < 1.0F)`.
* `Exceptions.ValueMustBeFiniteOrNaN(string paramName, object value)` and `IllegalPivotRadius(string paramName, object value)` pass the boxed value to `ArgumentOutOfRange(string, object, string)`.

No double parameter or non-float numeric literal appears on these paths. The invalid float is boxed as `System.Single`; no float-to-double conversion is required. NaN takes neither exception path. The existing product guards use float predicates, float comparison and boxed Single exception values as well. The early-return radius guard is equivalent for all values, including NaN. Changing it to the original negated condition does not explain or fix a caller-owned supplied-value discrepancy.

## Root-only next proof

Keep the failed V442 raw files and all successful restoration evidence unchanged. Keep the original caller DLL/source, original expected JSON, Frozen pins and strict stack-only comparison unchanged.

1. Replay the original frozen caller and genuine actor in the original frozen host to a **new** diagnostic output. Also replay the product actor with that identical host/caller. Compare all observations using the existing strict comparator. This separates actor behavior from the coverage runner execution context.
2. Capture JIT disassembly of `PivotReferenceCalls:Prime` and `PivotReferenceCalls:F` for original host and coverage runner. Inspect whether the literal seed is emitted as `0x7fc00001` or `0x7f800001`, and record optimization/tiering mode. The original host uses collectible `ActorContext`; the runner has a different loading/profiling context. The V430 launcher explicitly sets `COMPlus_ReadyToRun=0`, while the original capture script does not. These differences are leads, not accepted excuses or normalization rules.
3. If needed, execute diagnostic original-host controls with `COMPlus_ReadyToRun=0`, then an independently retained `COMPlus_TieredCompilation=0` control. Do not replace the original expected capture with those outputs. Runtime version equality alone does not establish compilation-mode equality.
4. A product change is justified only if these controls demonstrate a product semantic defect. Any such change requires fresh strict analyzer build, 18-row public metadata proof, whole-file coverage and exact unchanged-caller replay. This diagnosis is not acceptance and does not waive the current replay failure.

## Identities inspected

SHA256 values at diagnosis:

| File | SHA256 |
| --- | --- |
| `src/RPF.Input.Manipulations/ManipulationPivot2D.cs` | `a4768fda570f214e7779715384fd9555d063ed0fc36f4bdfb47671cdf92e3003` |
| `src/RPF.Input.Manipulations/ManipulationParameters2D.cs` | `23f9e9fd011b1513aaf8fbdc57a7d603eb6133706917776f7003710872eec431` |
| `src/RPF.Input.Manipulations/Manipulations2D.cs` | `86738b29c56bb9af59b6b0023822ffb1d1b819c2ad99e516bb59fe85496fc7f8` |
| `artifacts/pivot-v413-genuine-001/genuine-full.raw.json` | `509825dc25e976d6f77414a3139001171ced21fce357ed9eb50b8a5cf916166d` |
| `/workspace/scratch/pivot-v442-result-audit.json.candidate.json` | `017af84076021b2a88a2cf95a7c93ab44b1c9ee8b8b559398e059189945bcd4d` |
| `/workspace/scratch/pivot-v442-result-audit.json.comparison.json` | `f7da50d9fa5b51c4d593d8ad7a9aac8b3af738e46261e4f76ea49dbeeb4b2c9b` |

`group-differences.jq` reproduces the complete grouping and direct signaling counterexamples from these three retained JSON inputs. It has no write operation and no observation projection.

## Context host prepared for root execution

`ContextHost/ContextHost.csproj` is a small diagnostic host with no actor/caller compile references. Root can build it, then run `ContextHost.dll default ACTOR_DLL ORIGINAL_FROZEN_CALLER_DLL` for each actor. It explicitly loads the actor and caller into the default context and invokes only the original caller's public `Run` once. `shared-collectible` instead loads that same caller into a collectible context that resolves the exact canonical actor identity to the already loaded default-context actor. Its output records the unchanged raw result plus paths, SHA256s, MVIDs, context names and collectibility. This diagnostic is not the acceptance harness.

Root has reported additional diagnostic observations: original collectible CallerHost with the actual product yields quiet seed supplied/stored bits, matching original genuine; original genuine with `COMPlus_ReadyToRun=0` also yields quiet seed bits. These observations make actor behavior and ReadyToRun alone unlikely causes. Complete strict comparisons and compiler disassembly remain root-owned proof.

If shared-collectible mode reproduces original observations, an acceptance harness can potentially keep the actual product in the default context (where coverage instruments it) while loading the single original caller in a collectible context. That would preserve caller bytes and reproduce its original load characteristic without excluding product source. It must also remove eager default-context loading of the caller and the direct compile-time `PivotReferenceCalls.Run()` invocation, resolve only the exact parent-bound actor identity, prove one caller and one actor with their existing path/MVID/SHA guards, and keep the context strongly reachable through all audits. Coverage and exact replay must then both pass afresh. No harness or Frozen changes are made by V443.
