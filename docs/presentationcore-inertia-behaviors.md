Current validation: [actual managed results](validation/managed-contracts-2026-10-18/README.md) retain passing builds, 63 focused tests, whole-file coverage and exact runtime metadata. XmlAttributeProperties retains its reference-only BeforeFieldInit mismatch; genuine Windows behavior remains unverified. The source-preparation narrative below is historical where it describes pending checks.

# PresentationCore inertia behaviors

The proposed `System.Windows.Input.InertiaExpansionBehavior`, `InertiaRotationBehavior` and `InertiaTranslationBehavior` classes hold double-precision inertia settings in PresentationCore. Their internal bridge methods create the corresponding existing `System.Windows.Input.Manipulations` 2D behaviors and install them on the existing `InertiaProcessor2D`. The proposal adds a PresentationCore project reference to `RPF.Input.Manipulations`; it adds no substitute processor or engine changes.

Adoption, strict builds, exact reference/runtime metadata comparison and focused execution are **PENDING root validation**. This guide describes the proposed source contract. The [section dossier](validation/presentationcore-inertia-behaviors-2026-10-18/README.md) tracks the four-file scope and retained authority. Earlier [2D processor acceptance](validation/manipulations-processors-2026-10-17/README.md) is separate evidence and does not validate these wrappers.

## Settings and explicit assignment

| Wrapper | Initial velocity | Alternative targets | Additional setting |
| --- | --- | --- | --- |
| Expansion | `Vector`, initially `(NaN, NaN)` | `DesiredDeceleration`, initially `NaN`; `DesiredExpansion`, initially `(NaN, NaN)` | `InitialRadius`, initially `1.0` |
| Rotation | `double`, initially `NaN`, in degrees per millisecond | `DesiredDeceleration` and `DesiredRotation`, initially `NaN`; angular values use degrees | None |
| Translation | `Vector`, initially `(NaN, NaN)` | `DesiredDeceleration` and `DesiredDisplacement`, initially `NaN` | None |

Public constructors leave all explicit-set flags false. Internal constructors store an initial velocity without marking it explicitly assigned. Setting any property marks its flag, even when its value equals the default. Assigning either target clears the other target's flag and restores its unset sentinel. Vectors are copied values.

A null wrapper or one with no explicit settings is a no-op, including when the destination processor is null. Any explicit setting enables the internal bridge; expansion's radius alone is sufficient. The bridge uses the wrapper's velocity only when its velocity flag is set; otherwise it uses the velocity supplied to the bridge. These bridge methods are internal and do not introduce a public apply API.

## Validation and installation

The wrappers immediately reject `NaN` or either infinity for desired scalar settings: each `DesiredDeceleration`, rotation's `DesiredRotation`, and translation's `DesiredDisplacement`. The exception is `ArgumentOutOfRangeException` with parameter name `value`. Validation precedes every storage or flag change, so a rejected scalar assignment preserves the previous target selection and values. Negative finite scalars are stored by the wrapper.

Initial velocities, expansion's desired vector and expansion's radius are stored without wrapper validation. When applied, the existing 2D behavior validates the narrowed values: initial velocities must be finite, desired targets finite and nonnegative, and radius finite and at least one. Therefore assigning a wrapper setting and applying it are distinct operations. A finite double can overflow to float infinity; a tiny negative target can round to signed zero and satisfy 2D validation. The wrapper does not prevalidate doubles against the float domain.

The bridge constructs a fresh real 2D behavior, assigns velocity X then Y where applicable, assigns the selected target (expansion X then Y), and assigns expansion radius last. Only after these assignments succeed does it replace the processor's behavior. A failure during preparation leaves the previously installed behavior unchanged; the local partially assigned object is never installed. A null destination is only reached when the wrapper has explicit settings and local preparation succeeds.

Rotation converts each angular value using `degrees * Math.PI / 180.0` in double precision and then casts the result to float. Reordering this to multiplication by a precomputed ratio can change rounding or overflow. The internal `AngleUtil` also retains `radians * 180.0 / Math.PI`; both methods are in the proposed coverage scope.

## Scope of this section

The source proposal contains four product files including `AngleUtil.cs`, plus 20 proposed test methods expanding to 29 cases. Tests are designed to exercise internal constructors and bridges through reflection against the real existing 2D objects. Execution and measured coverage are **PENDING root validation**. The intended gate is at least 98% line and branch coverage per complete new product file; zero branch denominators are N/A.

This section does not connect an input device, route manipulation events, schedule processor advancement, or establish a native gesture pipeline. Linux portable execution, if validated, would not establish Windows or native manipulation behavior. No full input integration or release acceptance is claimed.
