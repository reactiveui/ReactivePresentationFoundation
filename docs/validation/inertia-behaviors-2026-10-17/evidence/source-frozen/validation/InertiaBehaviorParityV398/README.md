# Inertia behavior quartet V398 — source preparation only

This directory prepares a fresh, availability-gated genuine public caller for the 42 canonical declaration rows of `System.Windows.Input.Manipulations.InertiaParameters2D` and its three sealed behavior classes. It contains no executed observations, expected behavioral goldens, product changes, coverage measurements or acceptance. The preparer performed no build, test, runtime execution, Git operation, method IL/body inspection, Python or Node execution. Prior Manipulator2D availability and its 17,088 results do not establish this cohort's availability or behavior. Root alone runs and freezes this new cohort.

`Guidance/inertia-quartet-reference.jsonl` and `owner-reference.json` are byte-identical selected canonical records from V371. Base has zero public/protected declared members and an internal constructor; expansion/rotation/translation have 19/10/13 rows, consisting of a public default constructor and respectively 6/3/4 read-write single properties. The caller never constructs or subclasses the base, invokes a private/protected member, or runs an InertiaProcessor2D/native path. Caller adapters wrap the public sealed instances and use direct typed constructors/getters/setters. The public base identity and assignability observation creates only derived objects.

`GenuineCaller` compiles against only official Desktop **10.0.13 reference** `System.Windows.Input.Manipulations.dll` plus BCL. The distinct executable oracle is the unchanged Desktop **10.0.12 win-x64 runtime** actor with SHA256 `f5382c746f519157a90306b0dac265bf6c00179c4f3117ff9b76c35556c574e7`. Read `Guidance/PROVENANCE.md` for exact paths, origins and hashes. Guidance C#/resources/license are retained unmodified and never included in an executable project. No RPF output, source-derived expected value, exception text or fallback becomes a genuine expectation.

Root runs from `/workspace/ReactivePresentationFoundation` with a fresh absolute output directory:

```sh
bash validation/InertiaBehaviorParityV398/capture-genuine.sh /workspace/ReactivePresentationFoundation/artifacts/inertia-v398-genuine-001 Availability
```

The capture adapts V376's independent caller/host isolation and evidence guards. It checks exact inputs and preparation pins, byte-compares official reference cache and retained package actor, copies the entire genuine module directory, builds caller/host, freezes caller DLL/PDB/deps and host DLL/PDB/deps/runtimeconfig, retains restore assets/build logs/toolchain details/full source closure, verifies and retains every caller/host PDB source document, and records PE identities/MVID/reference flags/AssemblyRefs before and after. Original source/reference/runtime, frozen complete file hashes, bindings and exhaustive capture manifest survive failure. Builds are isolated from repository build inheritance using local Directory.Build files.

Root must review original exit/stderr/raw JSON, exact actor and all binding identities, `availabilityEstablished`, and all **17** successful availability rows: three constructors/all-getters, thirteen individual successful setters/all-getters, and one public base identity/assignability row. Readable bytes, successful compilation, a zero process exit, an expected-looking exception, or prior V376 success alone is insufficient. Failure blocks all genuine behavioral expectations; preserve diagnostics without a fallback actor.

After reviewing availability and guards, reuse the same unchanged frozen caller, host and runtime without a build:

```sh
bash validation/InertiaBehaviorParityV398/capture-full.sh /workspace/ReactivePresentationFoundation/artifacts/inertia-v398-genuine-001
```

`capture-genuine.sh <fresh-absolute-directory> Full` also gates availability before full execution. The host repeats the gate on every `Run`. Planned full output is **4,492 deterministic, ordered, unique outer rows**, all designed to return; expected setter rejections are nested observations. This is a source-level designed count, not an observed pass/error/exception inventory. Root must derive and pin actual case IDs, counts, nested results and exception inventories from new original genuine output before comparison. Duplicate IDs fail serialization.

For each invariant/en-US/fr-FR/tr-TR current/current-UI culture pair the matrix contains 1 culture row, 3 defaults, 1,014 individual setter rows (13 properties × 26 single bit patterns × default/target-seeded/deceleration-seeded histories), 26 property history rows, 68 ordered reset-pair rows, 3 whole-object lifecycle histories, and 8 expansion-axis histories: 1,123 rows per culture. Every state reads every public float property in a fixed order, including all default/reset NaN payload bits and the default radius.

The 26 patterns include both zero signs, signed least/largest subnormals, signed minimum normals, ±0.5, the floats immediately below/at/above 1, ±1/1.5/2, finite extremes, both infinities and four NaN representations. They expose finite-vs-nonnegative-vs-radius-at-least-one boundaries. The histories retain the complete object before, nested assignment result/error and complete after-state for every step, so invalid setters can be checked for preservation of all fields. Repeated successful values and both zero-sign assignment orders expose numerical `==` behavior and retained original zero sign. Forward/reverse boundary sweeps cover rejection followed by recovery. Desired target/deceleration pairs include same-property operations, opposite target resets, repeated equal assignments, invalid assignments between valid steps and chained reapplication. Expansion axes independently mutate both velocities and desired targets in both orders, preserving mismatched-but-publicly-reachable states without making processor consistency claims.

Public JSON interface: `InertiaReferenceCaller.dll` exports `InertiaReferenceCalls.Availability()` and `Run()`, both return serialized arrays `{id, observation:{result,error}}`. State is `{type, properties:[{name,value:{type,value,bits}}]}`. Each step is `{property,supplied,before,assignment:{result,error},after}`. Floats use invariant round-trip text and lowercase eight-digit exact IEEE single bits. Nine-field diagnostics retain `type,message,hresult,parameter,actualValue,stack,inner,loaderExceptions,aggregateExceptions` recursively, including boxed float ActualValue bits. Culture pairs are restored after `Run`. Keep raw stacks/binding paths as original diagnostics; any later exclusion must be explicit and narrow.

Unchanged frozen-byte replay:

```sh
dotnet artifacts/inertia-v398-genuine-001/frozen-host/CallerHost.dll artifacts/inertia-v398-genuine-001/frozen-runtime/System.Windows.Input.Manipulations.dll artifacts/inertia-v398-genuine-001/frozen-caller/InertiaReferenceCaller.dll Availability genuine
dotnet artifacts/inertia-v398-genuine-001/frozen-host/CallerHost.dll artifacts/inertia-v398-genuine-001/frozen-runtime/System.Windows.Input.Manipulations.dll artifacts/inertia-v398-genuine-001/frozen-caller/InertiaReferenceCaller.dll Run genuine
```

Actual replay substitutes only the absolute product actor path and origin `product`. Do not rebuild the caller against product. This source preparation establishes no runtime behavior, exact metadata parity, package/multi-TFM delivery, native processing, coverage or release acceptance.
