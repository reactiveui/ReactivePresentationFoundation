# Inertia behavior quartet V397 — SOURCE-DRAFT / PREP / HOLD

This is an isolated, unexecuted implementation proposal for the next `System.Windows.Input.Manipulations` cohort. It contains five executable C# files and an unchanged upstream MIT license under `ProductDraft/src/RPF.Input.Manipulations/`. No product source, project, package, existing `Manipulator2D`, its private helper, or root file was edited. No build, test, Git operation, Python, Node, genuine-runtime execution, decompilation, or private-body inspection was performed. Source text selection, comparison, and hashing are preparation, not validation results.

**HOLD:** The root agent is the sole runner. Public behavior against the genuine Microsoft implementation must be captured before acceptance. No runtime parity, strict emitted metadata, analyzer cleanliness, build/package success, or measured coverage is claimed here. The active package source remains frozen.

## Frozen contract and assembly placement

`Contract/inertia-reference.jsonl` contains the four exact records selected directly from the compressed authoritative `validation/ApiBaselineV134/capture/audit/reference-declarations.jsonl.gz`. A byte comparison confirmed that selection equals the existing V371 `Contract/deferred-inertia-reference.jsonl`; no declaration was reconstructed from guidance C#.

| Public type | Type flags | Base | Declared public/protected rows |
| --- | --- | --- | ---: |
| `InertiaParameters2D` | `Public, Abstract, BeforeFieldInit` | `System.Object` | 0 |
| `InertiaExpansionBehavior2D` | `Public, Sealed, BeforeFieldInit` | `InertiaParameters2D` | 19 |
| `InertiaRotationBehavior2D` | `Public, Sealed, BeforeFieldInit` | `InertiaParameters2D` | 10 |
| `InertiaTranslationBehavior2D` | `Public, Sealed, BeforeFieldInit` | `InertiaParameters2D` | 13 |

The exact total is **42 declaration rows**, including property accessors. Each sealed behavior has one implicit public parameterless constructor. Each read-write `System.Single` property contributes its property, getter, and setter rows. Expansion has `DesiredDeceleration`, `DesiredExpansionX`, `DesiredExpansionY`, `InitialRadius`, `InitialVelocityX`, `InitialVelocityY`; rotation has `DesiredDeceleration`, `DesiredRotation`, `InitialVelocity`; translation has `DesiredDeceleration`, `DesiredDisplacement`, `InitialVelocityX`, `InitialVelocityY`. Constructors are `Public, HideBySig, SpecialName, RTSpecialName`; getters/setters are `Public, HideBySig, SpecialName`; properties have metadata flags `None`. Setter parameters are named `value`, with flags `None`; no optional/default arguments occur.

The base has an explicitly **internal**, parameterless constructor, with no public/protected declared members. A protected constructor would add an API row and permit unsupported external subclasses. All four public types have no interfaces or generic parameters. There are no added public/protected methods or events, typed equality members, or `IEquatable` implementation. These are reference classes; readonly struct annotations are inapplicable. `#nullable disable` is deliberate to avoid new public nullable annotations. No public custom attributes are added. The behavior files use a documented `#pragma warning disable SST1473` solely for canonical exact floating-point comparisons; it emits no attribute and excludes no executable coverage. Exact emitted flags, scopes, constructor accessibility, and relevant custom attributes still require the root's strict metadata comparison.

Promote the five C# files only into the existing canonical `src/RPF.Input.Manipulations` assembly, without replacing `Manipulator2D.cs` or changing its private validation helper. The current project already has assembly name `System.Windows.Input.Manipulations`, package ID `RPF.Input.Manipulations`, ECMA public key selection before `build/WpfAssemblyIdentity.props`, and the repository's four runtime target frameworks. No second owner or facade is proposed. Reference identity remains version `10.0.0.0`, ECMA public key `00000000000000000400000000000000`, token `b77a5c561934e089`; the reference DLL's reference-assembly flag is evidence identity, not a flag to impose on executable product bytes.

## Public behavior implemented from licensed guidance

These are **source-derived hypotheses for subsequent genuine public observation**, not golden results.

| Operation | Proposed behavior |
| --- | --- |
| Public construction | Expansion `InitialRadius` is `1`; the other twelve property values are NaN. Each constructor also executes the internal base constructor. |
| All thirteen setters | Validate the argument first; only then compare ordinary floating-point numeric equality. If equal, do not write storage or reset another field. If different, perform the original ordered assignments. |
| Initial velocities | Accept every finite positive/negative float, including either signed zero and subnormals; reject NaN and both infinities. |
| Desired decelerations/targets | Accept every finite nonnegative float, including either signed zero; reject negative finite values, NaN, and both infinities. |
| Expansion `InitialRadius` | Accept finite values at least `1`; reject smaller values, NaN, and both infinities. |
| Expansion `DesiredDeceleration` change | Store deceleration, then set `DesiredExpansionY` to NaN, then `DesiredExpansionX` to NaN. This is the order of the original chained assignment's stores. |
| Expansion `DesiredExpansionX`/`Y` change | Store that target, then reset deceleration to NaN; preserve the other axis, radius, and velocities. |
| Rotation/translation desired value change | Store the assigned deceleration or target, then reset its mutually exclusive counterpart to NaN. Preserve velocities. |
| Rejected assignment | Throw before equality comparison or any storage write. Preserve every public property on the instance, including signed-zero bits and any existing target/deceleration values. |
| Equal assignment | Preserve stored bits. In particular, assigning `-0` to stored `+0`, or the reverse, leaves the original sign bit. Repeat assignment of a target also preserves the other expansion axis. |

Every rejected setter throws `ArgumentOutOfRangeException` with `ParamName == "value"` and `ActualValue` equal to the supplied boxed `System.Single`. Finite and nonnegative messages format the exact canonical property name with `CultureInfo.CurrentCulture`. The radius resource is a literal sentence. The BCL's parameter/actual-value suffix, culture formatting, and runtime differences must be compared through genuine observation.

The three English resource literals retained from `Guidance/Strings.resx` are:

```
Value of {0} must be finite.
Value of {0} must be finite and non-negative.
InitialRadius should be a finite number, greater than or equal to 1.
```

The minimal internal `InertiaValidation` helper includes only `CheckFinite`, `CheckFiniteNonNegative`, and `CheckRadius`. Their complete condition trees are reachable from public setter arguments. There is no unused generic property-name classifier, processor exception formatter, NaN-accepting validation path, test hook, private probe, dead helper, or coverage exclusion.

## Why processor internals are absent in this public scope

The upstream base's internal `Changed` event and `ProtectedChangeProperty` dispatch serve `InertiaProcessor2D`; the behavior classes' internal `CheckValid` methods also have only processor consumers. This draft contains no processor. The internal base constructor prevents any external derived type from exposing or subscribing to those internals, and all three constructible public subclasses are sealed. There is no public/protected subscription operation or other public member in this quartet that can invoke those processor checks. The remaining inherited `Object` methods add no route to them. Reflection, unsafe access, friend assemblies, and internal callbacks are outside the public-constructor/getter/setter scope.

Replacing event dispatch with direct guarded writes therefore preserves the proposed quartet's publicly observable state transitions. Internal event dispatch and `CheckValid` are intentionally absent, as are their otherwise unused helpers. This scope makes no claim about inertia processing, proportional-expansion checks at processing time, missing-parameter checks at processing time, or mutation while a processor is running. A future processor is not implemented or promised by this draft.

## Public-only whole-source coverage plan

The acceptance requirement remains **at least 98% line AND 98% branch coverage for every whole added executable source file**, including `InertiaParameters2D.cs` and `InertiaValidation.cs`, using only public constructors, getters, and setters. This source layout is intended to make 100% reachable coverage plausible; it is not a measurement. Report all five files and their unexcluded denominators individually, as well as the cohort total. No synthetic reflection mutation, internal access, test hook, line padding, or denominator filtering is permitted.

| File/path family | Required public observations and reachable branches |
| --- | --- |
| Base and three behavior constructors | Construct every sealed behavior; read every default property; compare identities of independent instances. The base's internal constructor executes through these public constructors. There are no base-only runtime branches. |
| All thirteen equality guards | For each property, assign a valid value different from its current value, read all fields, then assign exactly the same valid value and read again. Radius uses changed `2` and repeat `2`; all NaN-default fields use an ordinary finite value and its repeat. This reaches the write and no-write side of every guard. |
| Every finite velocity setter | Independently assign finite extrema, positive/negative normal values, positive/negative subnormals, epsilon, and both signed zeros. Reject canonical NaN, a second NaN payload, `+Infinity`, and `-Infinity`; recover with a finite assignment. This exercises `IsNaN` true/false and `IsInfinity` true/false through the public setters. |
| Every desired setter | Accept `0`, `-0`, epsilon/subnormals, ordinary positive values, and `float.MaxValue`. Reject negative finite extrema, a negative subnormal, NaNs, and both infinities. This covers the nonnegative helper's infinity, NaN, negative, and successful paths. |
| Radius setter | Accept `1`, `2`, `float.MaxValue`; repeat both `1` on default and an already stored `2`. Reject finite `0`, `-0`, the adjacent representable float below `1`, negative finite values, both infinities, and NaNs. Finite `<1` reaches the first short circuit; `+Infinity` reaches the second; NaN reaches the third; valid `1`/`2` reaches all false outcomes. |
| Expansion resets | Set X and Y to unequal finite targets; change deceleration and observe both NaNs. Set deceleration, then X and Y independently, checking the assigned target, preserved other axis, and reset deceleration. Repeat one target after setting the other axis, confirming no extra reset. Preserve radius and velocities throughout. |
| Rotation and translation resets | For each type, use deceleration → target → deceleration sequences, observing both fields after every step. Repeat the current assigned value in both modes. Observe unchanged velocities. |
| Signed-zero preservation | For every velocity and desired property, first store `+0`, assign `-0`, and retain the stored positive-zero bits; separately store `-0` from a nonzero/NaN state, assign `+0`, and retain negative-zero bits. Radius rejects either zero. |
| Exception state retention | Before every rejected assignment, snapshot all public property bit patterns on that object. Use states with desired targets selected and states with deceleration selected, then compare the complete after snapshot and exception shape, including actual-value bits. Also reject NaN on a NaN-default field to prove validation precedes equality handling. |

Use `BitConverter.SingleToInt32Bits` to observe finite values and signed zeros. Record NaN classification and optionally raw bits without converting them to invalid JSON numbers; record `ActualValue` type and bits explicitly. Use invariant, `fr-FR`, and `tr-TR` current/current UI cultures for message and state captures. The available English resource literals do not establish satellite-resource behavior under additional cultures.

The genuine and candidate callers must share this public observation vocabulary without linking the guidance or this draft into the genuine actor. Constructor/setter success, public value reads, exact actor binding/identity, and retained source hashes are needed; a thrown exception alone does not establish actor availability. Root execution must resolve any disagreement against genuine public behavior before promotion. Subsequent required gates include strict metadata, all four target builds/packages, a fresh package consumer, and the whole-source coverage threshold.

## Licensing and provenance notice

Reactive Presentation Foundation's proposed inertia behavior quartet adapts the .NET Foundation's MIT-licensed `InertiaParameters2D.cs`, `InertiaExpansionBehavior2D.cs`, `InertiaRotationBehavior2D.cs`, `InertiaTranslationBehavior2D.cs`, the used finite/nonnegative checks from `Validations.cs`, the used argument-range exception paths from `Exceptions.cs`, and the three canonical English `Strings.resx` resources quoted above. The original attribution remains in every C# file. `ProductDraft/src/RPF.Input.Manipulations/DOTNET-WPF-LICENSE.txt` reproduces the unchanged upstream copyright and full MIT permission notice. On later promotion, retain that license and add this adaptation/resource notice to the existing package's `NOTICE.txt`; this draft does not edit the active package notice.

The unmodified guidance and license are retained at `validation/ManipulationsCohortV371/Guidance/`. Their source is the [dotnet/wpf v10.0.0 archive](https://github.com/dotnet/wpf/archive/refs/tags/v10.0.0.tar.gz), retained at `validation/TextBufferParityV341/Guidance/wpf-v10.0.0.tar.gz` with SHA256 `6eaf366fa852f131b55e5efeea3731c2e4f6c8dbfa688431e8203b955f694b5d`. Member paths are under `wpf-10.0.0/src/Microsoft.DotNet.Wpf/src/System.Windows.Input.Manipulations/`; behavior/validation/exception files are under `System/Windows/Input/Manipulations/`, and `Strings.resx` is under `Resources/`. The full license comes from archive-root `LICENSE.TXT`.

`source-sha256.txt` records the complete draft, this README, the exact selected contract, and the frozen declaration/assembly metadata and licensed guidance inputs. Paths in that manifest are relative to the repository root. It deliberately excludes itself. These hashes identify preparation inputs and outputs; they do not certify compilation, genuine behavior, or coverage.
