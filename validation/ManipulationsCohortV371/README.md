# Manipulations cohort V371 — source preparation only

Select **`System.Windows.Input.Manipulations.Manipulator2D`**, one missing type and **14 canonical public declaration rows including accessors**, as the next bounded implementation. This is a coherent mutable value contract with no processor prerequisite. The inertia parameter quartet is 42 rows across four types and introduces unreachable processor validation/event behavior if copied whole. It remains deferred.

This directory prepares scope, canonical declarations, MIT source guidance and a public observation plan. It contains no candidate implementation, executable fixture, observed Microsoft runtime expectations, measured coverage or parity acceptance. The root agent is the sole runner. No build, test, genuine execution, Git command, decompilation, IL/body inspection or product edit was performed during this preparation.

## Frozen declaration evidence

`Contract/manipulator2d-reference.jsonl` is the unchanged selected record from `validation/ApiBaselineV134/capture/audit/reference-declarations.jsonl`. It retains exact signature encodings, flags, parameter names, accessor placement and class/valuetype distinctions. `Contract/owner-reference.json` is the selected assembly record from the same capture. `Contract/deferred-inertia-reference.jsonl` retains the four alternatives, with row counts 0/19/10/13 for base/expansion/rotation/translation.

| Contract | Exact canonical value |
| --- | --- |
| Full type name | `System.Windows.Input.Manipulations.Manipulator2D` |
| Raw and comparison owner | `System.Windows.Input.Manipulations` |
| Assembly version | `10.0.0.0` |
| Public key | `00000000000000000400000000000000` (ECMA; token `b77a5c561934e089`) |
| Reference assembly flag | `true`; metadata-only forwarding facade `false` |
| Retained reference MVID | `c4eb0d5c-5d47-4445-86f6-fef64862042f` (evidence identity, never a required candidate MVID) |
| Type flags | `Public, SequentialLayout, Sealed, BeforeFieldInit` |
| Base / interfaces / generic parameters | `System.ValueType` / none / none |
| Shape | Mutable non-readonly struct; no explicit public parameterless constructor; no `IEquatable<Manipulator2D>` or typed `Equals` declaration |

All 14 rows below are declared on this type. No optional/default parameters occur. Constructor and setter parameters have metadata flags `None`.

| # | Kind | Typed declaration | Member metadata flags |
| --- | --- | --- | --- |
| 1 | constructor | `public Manipulator2D(int id, float x, float y)` | `Public, HideBySig, SpecialName, RTSpecialName` |
| 2 | method | `public override bool Equals(object obj)` | `Public, Virtual, HideBySig` |
| 3 | method | `public override int GetHashCode()` | `Public, Virtual, HideBySig` |
| 4 | accessor | `public int get_Id()` | `Public, HideBySig, SpecialName` |
| 5 | accessor | `public float get_X()` | `Public, HideBySig, SpecialName` |
| 6 | accessor | `public float get_Y()` | `Public, HideBySig, SpecialName` |
| 7 | accessor | `public void set_Id(int value)` | `Public, HideBySig, SpecialName` |
| 8 | accessor | `public void set_X(float value)` | `Public, HideBySig, SpecialName` |
| 9 | accessor | `public void set_Y(float value)` | `Public, HideBySig, SpecialName` |
| 10 | operator | `public static bool operator ==(Manipulator2D manipulator1, Manipulator2D manipulator2)` | `Public, Static, HideBySig, SpecialName` |
| 11 | operator | `public static bool operator !=(Manipulator2D manipulator1, Manipulator2D manipulator2)` | `Public, Static, HideBySig, SpecialName` |
| 12 | property | `public int Id { get; set; }` | `None` |
| 13 | property | `public float X { get; set; }` | `None` |
| 14 | property | `public float Y { get; set; }` | `None` |

The row archive is stronger than the abbreviated C# table. It does not capture all custom attributes: later strict public metadata verification must additionally check relevant emitted attributes, layout and owner scopes from the reference, without inspecting private implementation bodies. Upstream source has conditional naming-analysis suppressions, which do not justify adding public members or interfaces. Source scans of `src`, `schema` and `tools` found none of the five candidate type names on this preparation date.

## Public behavior and finite-input boundary

The following are **MIT-source-derived hypotheses to verify**, not captured genuine goldens. Guidance files are unmodified archive members and are never to be compiled into the candidate or oracle.

| Public operation | Source-derived behavior and observation |
| --- | --- |
| `default(Manipulator2D)` / `new Manipulator2D()` | Zero `Id`, `X`, `Y`; implicit value-type initialization, no extra declared constructor. |
| Three-argument construction | Validate `x` before `y`; then store all three arguments exactly. All `int` IDs are accepted. |
| `Id` setter | Store any `int`; coordinates remain unchanged. |
| `X` / `Y` setters | Accept every finite `float`, reject NaN and either infinity before mutation; preserve the other fields. No nonnegative constraint. |
| Invalid constructor coordinate | `ArgumentOutOfRangeException`, `ParamName` is lowercase `x` or `y`, `ActualValue` is the supplied boxed `float`. Both invalid chooses `x`. |
| Invalid property coordinate | `ArgumentOutOfRangeException`, **`ParamName` is `value`**, `ActualValue` is the supplied boxed `float`. The English resource formats `Value of X must be finite.` or `Value of Y must be finite.`; the full exception message adds BCL text and is culture/runtime dependent. |
| `==` | Compare `Id`, then `X`, then `Y`, using ordinary numeric equality with short circuit. Positive and negative zero compare equal. |
| `!=` | Negate `==`. |
| `Equals(object)` | Boxed `Manipulator2D` delegates to `==`; null and another type return false. |
| `GetHashCode()` | XOR the three BCL field hashes: `Id.GetHashCode() ^ X.GetHashCode() ^ Y.GetHashCode()`. Observe repeatability, copy/equal consistency, and exact XOR on each actor. |
| Copy and boxing | Mutating a copy leaves the original intact; boxing stores a value copy. No reference identity contract. |

Coordinate storage should be observed through `BitConverter.SingleToInt32Bits`, including `-0.0f`, positive/negative subnormals, `float.Epsilon`, `float.MinValue`, `float.MaxValue` and ordinary positive/negative finite values. Observe invalid `ActualValue` as bits as well, with explicit NaN classification to avoid serializer rejection. Test canonical NaN and at least one distinct NaN bit pattern through public arguments. No public constructor/setter can put NaN or infinity into a successful instance; do not create impossible states with reflection, unsafe writes or private access to force equality branches.

## Whole-new-source coverage feasibility

The acceptance target for the later implementation is **at least 98% lines and 98% branches across every new executable production source file**, with public callers only. This is feasible for the selected contract, but is not a measurement or guarantee before root execution. A small implementation should carry only this struct and a finite-validation/exception path consumed by its public members. Preserve the upstream public semantics while omitting unneeded internal generality. A separate helper file, if introduced, belongs in the same whole-source denominator.

Do not copy all of `Validations.cs` or `Exceptions.cs` into product. `IsFiniteOrNaN`, `CheckFiniteOrNaN`, nonnegative validation, inertia/pivot/timestamp exceptions and formatting for processor diagnostics are unused by this type and cannot be reached through its API. Even the generic upstream `IsPropertyName` helper has an unreachable branch here: all possible internal argument names are `x`, `y`, `X`, `Y`, so `firstLetter >= 'A'` can never be false. Give a minimal private validation helper the explicit display name and exception parameter name, or use equivalent per-call validation. This preserves public behavior without carrying dead executable generality. No coverage exclusions, line padding, private probes, test hooks or fabricated inputs are permitted.

Minimum public observation matrix for complete reachable branch coverage:

| Family | Required public cases |
| --- | --- |
| Successful creation/storage | Default; independent construction; IDs zero/negative/int minimum/int maximum; all finite boundaries above; each getter and each setter. |
| Finite predicate paths | Finite, NaN and infinity independently in constructor `x`, constructor `y`, property `X`, property `Y`; both infinity signs; valid and invalid setter repeated on the same value. |
| Validation order/state | Both constructor coordinates invalid; valid `x`/invalid `y`; invalid `X`/`Y` leaves the full old value and its hash unchanged; valid recovery after rejection. |
| Equality short circuit | Equal triple; ID-only mismatch; equal IDs/X-only mismatch; equal IDs/X and Y-only mismatch. Run both operators and boxed object equality over ordered pairs. |
| Object type check | Null; unrelated object; boxed equal value; boxed unequal value. |
| Hash and copy semantics | Every sample's XOR relation; equal independent value; struct copy before/after each field mutation; positive/negative zero equal hash; object box before original mutation. |

Use invariant, `fr-FR` and `tr-TR` current/current UI cultures when capturing exception shape and messages. Culture-sensitive messages require genuine comparison or an explicit documented normalization. A thrown exception by itself does not establish actor availability or expected behavior.

## Why the inertia quartet is deferred

The base is `Public, Abstract, BeforeFieldInit` with **zero public/protected declared rows** and an internal constructor; the three behaviors are `Public, Sealed, BeforeFieldInit`, base `InertiaParameters2D`, no interfaces, public parameterless constructors, and respectively 6/3/4 read-write `float` properties. A protected base constructor would be an API addition.

The copied source locates the blocking internal consumption precisely:

- `Guidance/InertiaParameters2D.cs:27` changes values and emits its internal `Changed` event; its subscribed branch at line 36 requires a consumer absent from the quartet.
- `Guidance/InertiaProcessor2D.cs:419` and line 426 remove/add event handlers; its `Process` path at lines 983–985 calls each internal `CheckValid`.
- `Guidance/InertiaExpansionBehavior2D.cs:264`, `InertiaRotationBehavior2D.cs:136` and `InertiaTranslationBehavior2D.cs:159` contain processor-only consistency checks. No public getter/setter in the quartet invokes them.

A later quartet-only scope can honestly promise default fields, finite/range validation, desired-target/deceleration resets, equality-assignment effects observable in public values, and invalid-assignment state preservation. It cannot claim processing, proportional-expansion consistency enforcement, inertia execution or change-during-running behavior. To attain the coverage gate it must omit unused processor internals until their public processor consumer is implemented, or broaden scope and verify that processor. The 14-row struct avoids this scope coupling.

## Product/package implications for the next task

The canonical owner has no product project today. Add a BCL-only product project, provisionally `src/RPF.Input.Manipulations/RPF.Input.Manipulations.csproj`, with `AssemblyName=System.Windows.Input.Manipulations`, `PackageId=RPF.Input.Manipulations`, and the ECMA public signing key selected **before** importing `build/WpfAssemblyIdentity.props`. `src/RPF.Ribbon/RPF.Ribbon.csproj` is the existing ECMA owner/package example. Set `AssemblyOriginatorKeyFile=$(MSBuildThisFileDirectory)../../build/keys/microsoft-ecma-public.snk`; the identity import otherwise defaults to a different WPF key. Keep the existing `SignAssembly=true`, `PublicSign=true`, `AssemblyVersion=10.0.0.0` convention. The reference's `ReferenceAssembly=true` flag identifies reference bytes; the candidate runtime assembly must be executable and not a reference assembly.

`src/Directory.Build.props` inherits `RPFRuntimeTargetFrameworks` from the root: **`net8.0;net9.0;net10.0;net11.0`**. The new product should inherit all four; net10-only fixture execution cannot establish multi-TFM delivery. The separately declared consumer Windows TFMs are `net8.0-windows;net9.0-windows;net10.0-windows;net11.0-windows`. They are consumer SDK inputs, not new Windows-only product targets. The upstream project is pure managed C#/resources with x86/x64/arm64 declarations and a non-runtime reference-project edge (`ReferenceOutputAssembly=false`); this does not require candidate architecture restrictions or a WPF project dependency.

Add the actual product to `RPF.slnx` and ensure its package is emitted/delivered. The SDK package includes no runtime dependency itself (`SuppressDependenciesWhenPacking=true`), and `src/RPF.Sdk/Sdk/Sdk.targets` has explicit portable package lists for normal and central package management. For SDK availability, add the new package to both relevant lists or a justified transitive product edge, then prove fresh consumer restore/compile/runtime selection. The new leaf contract requires **no PresentationCore, WindowsBase, System.Xaml, native, Rust or UI runtime dependency**. Do not place its type in an existing assembly or add a fake dependency solely to obtain delivery. Decide any broader PresentationCore/SDK exposure in the root implementation task, with package evidence.

Carry the .NET Foundation MIT header and package the retained upstream license/notice as done by Ribbon. `GenerateWpfApi` is unnecessary for this handwritten 14-row cohort; adding the new project to generator owner lists without schema evidence would broaden the task.

## Root-only next action and gates

The next task is to implement and integrate **only `Manipulator2D`**, then independently prove its 14 exact public rows and finite-value/object equality/hash behavior. First establish whether the retained genuine assembly can execute on this host using an independently compiled public caller and frozen official reference. The retained **10.0.13 reference** and **10.0.12 win-x64 runtime** are different artifacts and versions; identify both, their loaded dependency closure, file hashes, MVIDs, reference-assembly flags and actual actor bindings. Availability must perform successful construction/mutation/equality/hash operations; compilation or a readable DLL is insufficient. Preserve original failure evidence if blocked and report runtime parity unverified.

The MIT-source-guided public matrix can verify the actual candidate independently even if genuine execution is blocked. It cannot replace Microsoft runtime evidence. Later acceptance also needs all four target-framework builds/packages, a fresh SDK/package consumer, strict owner/signature/flags/attributes, and the unexcluded whole-new-source line/branch gate. This preparation grants none of those outcomes.

## Provenance

The official archive was already retained at `validation/TextBufferParityV341/Guidance/wpf-v10.0.0.tar.gz`; its SHA256 is `6eaf366fa852f131b55e5efeea3731c2e4f6c8dbfa688431e8203b955f694b5d`. Source origin: [dotnet/wpf v10.0.0 archive](https://github.com/dotnet/wpf/archive/refs/tags/v10.0.0.tar.gz). `Guidance/*.cs`, `Strings.resx` and the upstream project are exact members under `wpf-10.0.0/src/Microsoft.DotNet.Wpf/src/System.Windows.Input.Manipulations/`; C# files are under `System/Windows/Input/Manipulations/`, resources under `Resources/`. `Guidance/DOTNET-WPF-LICENSE.txt` is the exact archive-root `LICENSE.TXT`.

Direct official source: [Manipulator2D](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/System.Windows.Input.Manipulations/System/Windows/Input/Manipulations/Manipulator2D.cs), [validations](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/System.Windows.Input.Manipulations/System/Windows/Input/Manipulations/Validations.cs), [exceptions](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/System.Windows.Input.Manipulations/System/Windows/Input/Manipulations/Exceptions.cs), [resource strings](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/System.Windows.Input.Manipulations/Resources/Strings.resx). These are licensed implementation guidance, not observations from installed Microsoft runtime code.

Canonical declaration input SHA256: `200be3a753b892f2d26e75aaea8f3c5e2dc74af949e1c18acf464c99a1cc9407`; assembly metadata input SHA256: `c4f9d1ec10e1505a7912d309f336a9c65fa06785d628305b3eb005120f0416e6`. Reference DLL SHA256: `fa0996b72be0c7f2359f4e44105cef4fc8254d65c1360bb9f53052440d5b9c55`; retained runtime path `artifacts/resource-reference-exception/oracle/System.Windows.Input.Manipulations.dll`, SHA256 `f5382c746f519157a90306b0dac265bf6c00179c4f3117ff9b76c35556c574e7`. Only file hashing and previously captured public metadata were used here. `prepared-sha256.txt` records the copied source and selected contract file identities.
