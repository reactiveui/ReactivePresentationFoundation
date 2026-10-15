# DependencyProperty and key nullable call-boundary plan

Frozen before proof and approved bounded scope; no product edits in this worktree. Fresh detached `/tmp/rpf-api-workers/dependency-property-nullable-plan` was created at `88e34df74d020c96e328485c1bb9759cbf5b3c36`, the CI-only descendant of requested e18. The required recorded fast-forward pull under `/workspace/rpf-main-pull.lock` then selected published `b2232f5f081b2df3b4a9ae9f14135025eb3058b5`, containing the DO equality repair. Both published changes are preserved.

## Coherent before inputs

The retained published Args 18-product closure is copied into `products-before` and guarded. Of its 534 producer inputs, 533 match the pulled parent, including selected DP/key sources and schema/templates. The single expected difference is DependencyObject.cs, changed by the newly published identity repair. That before closure is used honestly for the unchanged selected DP/key contracts and operational graph; it is not called whole-WB source-identical to b223. Candidate normal builds must compile b223's actual DO identity methods. Metadata tools inspect pinned WPF 10.0.13 public declarations only; no Microsoft implementation bodies are read or executed.

The corrected public/protected accessor policy excludes inaccessible private accessor NRT states and retains raw reflection views separately. DP and DependencyPropertyKey have exactly **80 mismatched nullable views: 74 primary positions plus six duplicate property views**. DP contributes 76 views (71 primary plus five property views); key contributes four (three primary plus one property view). All mismatching reference positions are canonical Unknown. Primitive slots remain controls.

The existing 30 callable rows, eight properties and one visible field match canonical CLR member names/types, visibility, virtual/final/newslot flags, parameter names/defaults/modifiers, base types and interfaces. Both classes are legitimately sealed, have no public/protected constructor, and stay that way. Existing semantic TypeConverterAttribute debt and seven CompilerGenerated getter markers in these two types are retained separately; the broader five-type family has eleven such getter markers. No cleanup of these attributes is in this feature.

## Unchanged genuine/source-SDK caller proof

Genuine and actual SourceSdk projects link the same physical `Shared/PropertyCalls.cs`. Both retain nullable analysis, analyzers and warnings-as-errors. SourceSdk imports actual RPF SDK props and targets and supplies the guarded six managed products. No caller `!` or warning suppression is present.

Final genuine: zero warnings/errors, 3.21 seconds. Before actual SDK: ten compiler diagnostics, nine CS8604 and one CS8603, 3.42 seconds. All ten Register/RegisterAttached/RegisterReadOnly/RegisterAttachedReadOnly overloads appear with canonical named arguments. C# flow analysis coalesces subsequent warnings for reused forwarded variables, so diagnostic count is not an API/position coverage count. The fixture is not artificially split to inflate warnings.

Other real source cases cover both AddOwner and OverrideMetadata overloads, GetMetadata(Type), already-compatible instance/descriptor metadata overloads as controls, key OverrideMetadata/getter, nullable requested-value validation and existing IsValidType, Name and UnsetValue controls. The failing validator return is an actual registered non-null validator. Nullable identifier/type/key/metadata forwarding is admission-only, not a claim that null identifiers are valid runtime arguments.

No independent PM/UI getter debt is used: the fixture does not return their nullable DefaultValue/callback properties. It also builds/runs against already-published DO nullable boundaries rather than masking unboxing failures.

Frozen genuine DLL `5aaf929b0b50caf774039dcf85fe781a551e8a66eab3fd45b10677d405c2f209` executes its actual valid registration/authorization graph successfully on the before closure. It registers writable and read-only validated properties, writes and reads both, queries metadata by type/instance/descriptor, adds an unrelated owner, overrides derived metadata through the property and key, observes real derived defaults, invokes validation and clears a read-only assignment with its real key. The graph returns true. No runtime failure was weakened or omitted. Genuine Windows WPF itself was not executed on Linux.

## Exact proposed 24 header islands

DependencyProperty, 22 islands:

1. Public static readonly `object UnsetValue` field: canonical Unknown; retain exact Public/Static/InitOnly flags and initializer `new()`. Restore annotation analysis before the initializer expression if syntax permits.
2. Five reference properties: Name, PropertyType, OwnerType, DefaultMetadata, ValidateValueCallback. Keep getter-only shape and current storage.
3. All ten static registration declarations: Register (three overloads), RegisterAttached (three), RegisterReadOnly (two), RegisterAttachedReadOnly (two). Preserve `typeMetadata` versus `defaultMetadata`, all names/overload resolution, return types and parameter states exactly.
4. Six other method declarations: AddOwner (two), OverrideMetadata (two), GetMetadata(Type), IsValidValue(object).

DependencyPropertyKey, two islands:

1. Getter-only DependencyProperty reference property.
2. OverrideMetadata(Type forType, PropertyMetadata typeMetadata).

Already compatible IsValidType(object), ToString(), GetMetadata(DependencyObject), GetMetadata(DependencyObjectType), primitive GlobalIndex/ReadOnly/GetHashCode and both sealed class/constructor contracts remain controls. Do not rewrite or re-normalize them. Private constructors are outside the declaration scope and remain untouched.

Use narrow annotation islands matching actual reference per-position states. Remove nullable markers only from affected canonical declarations where required for Unknown; restore annotations before bodies/base initializers/field initializer expressions. Keep warnings enabled and all authored private field/constructor/helper annotations unchanged. No fields, methods, wrappers, converters, attributes other than necessary nullable carriers, runtime guards or optimizations are added.

## Synthesized field semantics

RPF-only field snapshot is retained in `field-baseline.json`; it does not inspect Microsoft private fields. Five getter-only DP properties and the key property use compiler-synthesized private backing fields. Their current CLR types, names, order, InitOnly/static flags, modifiers and non-nullable attributes must remain identical. Matching the public properties intentionally changes **six synthesized private NRT carriers**: four DP reference fields currently NotNull plus DP's validator field Nullable, and key's property field NotNull, to Unknown. The public UnsetValue field adds its own intentional NotNull→Unknown carrier change. Authored private state, internal Storage, private constructor parameters and their effective NRT remain unchanged. Do not claim every private metadata byte is identical; do not replace storage or add explicit substitute fields to conceal the carriers.

## Preservation and after gates

Implementation starts in a fresh pulled current-main worktree after orchestrator review. The current main may include newer DO equality, PM/UI, current-value or dispatcher changes. The selected historical before contract remains valid only with matching selected-source guards; compile the candidate from the actual new parent. Never copy older private bodies or whole files over newer sections. Nonvirtual DO implementation is still deferred until P1/P2 land and is unrelated to this feature.

Preserve RegisterCore owner/name/type/default/validator checks, validation callbacks, global identity allocation, metadata cache locking/weak inventory, read-only key authority, registration/override reentry/first-error behavior and object lifetimes. Preserve static/instance constructor and field initializers explicitly. Body/initializer token and symbolic emitted-IL proofs should report no execution changes; compare actual fields and all authored private/constructor NRT separately from the seven intentional public/synthesized field carriers.

Require the same physical source genuine0/SDK10→SDK0, the same frozen genuine DLL graph before/after, exact selected public 80→0 NRT views, unchanged CLR/non-NRT/semantic attributes including existing debts, matching template/source/product/caller guards, and normal strict WB→PC→facade→PF plus fresh appropriate affected actors. Runtime regression source and assertions remain unchanged; record separate WB and PF source epochs/counts, and explicit serial execution where required by existing global resource-cache tests. No CPU or memory improvement is claimed for an annotation-only change whose emitted execution is preserved.

No heavy build or product edit is authorized by this read-only proof alone; the orchestrator's subsequent section approval controls implementation. No WebBrowser, native, signing/Python, root README/worklist or Git commit changes are included.
