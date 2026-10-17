# Shared manipulation source draft (V451)

This is a source-only implementation draft of five shared public types, retained outside product sources and project wiring. No build, test, runtime probe, oracle, metadata execution, coverage run, Git, Python, or Node operation was performed for V451. Source review and hashing do not establish parity or acceptance.

## Canonical scope

`reference-declarations.jsonl` retains the five complete, unchanged JSONL records from `../ManipulationProcessorScopeV439/reference-declarations.jsonl`; it is authoritative. `exact-contract.txt` is their readable derivative. The frozen owner remains `System.Windows.Input.Manipulations`, version `10.0.0.0`, MVID `c4eb0d5c-5d47-4445-86f6-fef64862042f`.

| Draft type | Base | Getter rows | Property rows | Field rows | Total rows |
| --- | --- | ---: | ---: | ---: | ---: |
| ManipulationDelta2D | System.Object | 7 | 7 | 0 | 14 |
| ManipulationVelocities2D | System.Object | 5 | 5 | 1 | 11 |
| Manipulation2DStartedEventArgs | System.EventArgs | 2 | 2 | 0 | 4 |
| Manipulation2DDeltaEventArgs | System.EventArgs | 5 | 5 | 0 | 10 |
| Manipulation2DCompletedEventArgs | System.EventArgs | 4 | 4 | 0 | 8 |
| Total | | 23 | 23 | 1 | 47 |

All five are public, nonabstract, nonsealed classes with canonical raw type flags `Public, BeforeFieldInit`, empty public interface/generic-parameter arrays, and no public/protected constructor. Actual internal constructors prevent implicit public constructors. Explicit getter bodies preserve ordinary public `HideBySig, SpecialName` accessors without auto-property getter `CompilerGeneratedAttribute`. Properties are read-only with flags `None`; they expose `Single` or the exact shared reference types in the JSONL. `Zero` is a public static readonly field with raw flags `Public, Static, InitOnly`, initialized without an explicit type constructor so the class retains `BeforeFieldInit`. `#nullable disable` follows the unannotated canonical shape.

## Source and adaptation

The source is adapted from public MIT-licensed dotnet/wpf tag `v10.0.0`: <https://github.com/dotnet/wpf/tree/v10.0.0>. The retained public archive is `validation/TextBufferParityV341/Guidance/wpf-v10.0.0.tar.gz`, SHA256 `6eaf366fa852f131b55e5efeea3731c2e4f6c8dbfa688431e8203b955f694b5d`. V439 retains the unchanged six relevant guidance files. `SOURCE-SHA256SUMS` records their exact source hashes, with paths relative to repository root; `source-provenance.tsv` maps them to archive members and drafts. `DOTNET-WPF-LICENSE.txt` is copied unchanged from that capsule, and every draft retains the .NET Foundation MIT notice.

The adaptation preserves upstream field storage, constructor argument order, assignment/reference identity, numeric types, explicit getter behavior and velocity factory behavior. It adds the repository attribution, file-scoped namespaces, explicit `System` imports where needed, unannotated-nullability context, and concise documentation. DEBUG-only `Debug.Assert` calls and their `Validations` dependency are omitted; they are absent from the upstream release execution path and are not replaced with public validation. No runtime checks, normalization, copies, new public members or fallback values are added.

The upstream internal `Lazy<T>` is colocated at namespace scope in `ProductDraft/ManipulationVelocities2D.cs`, keeping exactly five implementation files. It is the source-local helper, not `System.Lazy<T>`. All of its implementation remains in the eventual denominator. It stores explicit values eagerly, or calls the factory on first access, caches the first successfully returned value, clears the factory reference only after that success, and then reuses the cached value. A throwing factory remains installed and can be called again. The helper is not thread-safe and does not add exception caching or synchronization. The four velocity components have separate lazy cells; both expansion getters share the fourth cell. No constructor reads a delegate. Factories retain the real sequence's original deferred history timing.

## Real consumers and internal contract

The draft has no product project, stand-in processor, fake public constructor, reflection construction path, private test hook, or coverage exclusion. Its only external implementation dependency is the BCL (`System.Object`, `System.EventArgs`, `System.Func<T>`); `Lazy<T>` is included here. Genuine processors must be compiled into the same assembly so they can invoke these exact internal constructors:

| Type | Actual internal constructor | Real caller |
| --- | --- | --- |
| ManipulationDelta2D | `(float translationX, float translationY, float rotation, float scaleX, float scaleY, float expansionX, float expansionY)` | ManipulationSequence; InertiaProcessor2D |
| ManipulationVelocities2D | `(float linearVelocityX, float linearVelocityY, float angularVelocity, float expansionVelocity)` | Zero initialization; InertiaProcessor2D |
| ManipulationVelocities2D | `(Func<float> getLinearVelocityX, Func<float> getLinearVelocityY, Func<float> getAngularVelocity, Func<float> getExpansionVelocity)` | ManipulationSequence |
| Manipulation2DStartedEventArgs | `(float originX, float originY)` | ManipulationSequence |
| Manipulation2DDeltaEventArgs | `(float originX, float originY, ManipulationVelocities2D velocities, ManipulationDelta2D delta, ManipulationDelta2D cumulative)` | ManipulationSequence; InertiaProcessor2D |
| Manipulation2DCompletedEventArgs | `(float originX, float originY, ManipulationVelocities2D velocities, ManipulationDelta2D total)` | ManipulationSequence; InertiaProcessor2D |

This shared draft is coordinated with `ManipulationProcessorImplementationV453` and `InertiaProcessorImplementationV452`. Each processor must reference these five definitions without duplicating public types. The shared values and event args cannot be accepted alone by manufacturing callers; their genuine public observations are processor events and `ManipulationVelocities2D.Zero`.

## Future genuine validation and coverage gate

The V439 oracle plan remains unexecuted. Future validation must use the same deterministic public caller on the genuine Microsoft implementation and the candidate, recording ordered event sender/reference identity, event origins, every delta/cumulative/total field and five velocity bit patterns. Getter repetition must confirm retained object identity, raw float values, and cached results. `Zero` must retain one public field reference and five positive-zero values.

Use real manipulation started/delta/completed events for all three event-argument types and the deferred velocity constructor; use real inertia delta/completed events for nonzero eager velocities. Read every public getter twice on real returned objects. Retain unobserved velocity objects across further moving/stationary samples, completion and a new manipulation, then first-read each component at separately recorded positions. Also read one component early while deferring others, and exercise both expansion getter orders; this distinguishes the shared expansion cell and independent lazy snapshot timing. Recheck retained objects after processor advancement.

The eventual whole-code denominator must include all five files, every constructor and explicit getter, the complete colocated `Lazy<T>` implementation, and the static `Zero` initializer. It must also include all other new/changed processor/dependency files in full. Require at least 98% line and 98% branch coverage from real public paths, with retained machine-readable evidence and uncovered-span review. No coverage or executable result is claimed here. The independent shared-only source review does not satisfy that gate.

`SHA256SUMS` freezes every V451 artifact except itself, with paths relative to this directory.
