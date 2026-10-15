# Independent Style/Setter review — initial snapshot

Reviewed read-only source at `/dev/shm/rpf-style-setters-e9a0ebe`, starting HEAD `e9a0ebeab70528954660c48e919d759def790590`. This is a bounded compatibility review, not a claim of complete WPF parity. No builds, product edits, frozen fixture edits, or Microsoft implementation source inspection were performed. Exact source hashes are in `initial-source-hashes.json`.

## Concrete issue sent for repair

**P1: A style trigger can be permanently sealed with an unsupported named setter target.** In this snapshot `Style.ValidateTrigger` checks property/value types but does not reject `Setter.TargetName`. `Style.AddSetterValue` rejects every non-null TargetName. Therefore an inactive property trigger with a named setter passes explicit Seal and actual initial application; activation reaches AddSetterValue and throws. The style has already become immutable and cannot be repaired in place. This conclusion follows directly from local code; it makes no assertion about undocumented Microsoft validation timing. Root and implementation worker were notified. Required regression: inactive named style trigger fails Seal, leaves style/trigger/setter graph structurally editable, can be corrected and sealed; existing actual ControlTemplate named targets continue working.

## Actual reference metadata

Ran the already-built `StyleSetterAudit.dll` against the actual pinned Microsoft.WindowsDesktop.App.Ref 10.0.13 PresentationFramework.dll and the candidate PresentationFramework.dll. Tool reads PE metadata only. Results: `reference-10.0.13.json`, `candidate-initial.json`. Reference DLL SHA-256 `bc08e2cdc2396a5ba481c77184c529c201e6d234de4d7b5773241a61cf1a02a8`, ReferenceAssembly=true. The independently extracted reference declarations match the worker-provided reference declarations.

SetterBase and SetterBaseCollection public/protected method signatures match their selected reference declarations, including abstract SetterBase, protected CheckSealed, sealed Collection<SetterBase> collection, public constructor and IsSealed. Setter is inheritable, derives SetterBase, and has matching constructor/property signatures. Style is inheritable, derives DispatcherObject, and has matching core constructors, SetterBaseCollection getter, IsSealed and Seal signatures. Internal IStyleSealable interfaces are implementation additions.

The comparison also confirms deliberate gaps: Setter does not implement ISupportInitialize and lacks public static ReceiveMarkupExtension/ReceiveTypeConverter; Style lacks Resources, namescope/ambient/markup interfaces and metadata attributes. TriggerBase differs in base class/abstractness; Trigger/DataTrigger remain sealed; BindingBase and ConditionCollection declaration gaps persist. Derived trigger Setters getters are inherited in the candidate rather than declared directly. These facts prevent a complete API-parity claim, but the documented bounded core work is real and has no detected fake public API or no-op sealing facade. Source audit casts unsupported SetterBase types explicitly instead of silently ignoring them.

## Lifecycle and graph review

The complete reachable structural definition graph is prepared before dependency-property validators run. Reference equality deduplicates shared definitions; a distinct active-ancestor set rejects BasedOn cycles. A finally block resets tracked guards on failure and commits children before parent Style dispatcher detachment on success. Already-sealed shared nodes remain sealed. Style property getters and mutable-owner collection mutations verify dispatcher access; public SetterBase has no dispatcher base, consistent with reference metadata. DefaultControlStyle seals before concurrent global publication. Explicit and implicit FrameworkElement application call CollectValues, which seals the actual style, not a copy. FrameworkContentElement explicit styles also call CollectValues.

Rollback is structural only: a Freezable value may have been frozen by an earlier Setter.ValidateSeal before a later definition fails. Current documentation says structural editability is restored and does not promise reversing arbitrary user callback or Freezable side effects. Do not broaden that claim. This review found no failure-cleanup exception masking within the shown FinishSeal methods.

DataTrigger.Binding and Condition.Binding references become nonassignable, but their retained Binding objects remain mutable, and arbitrary Source/Converter/Value objects are not made immutable by the wrapper guards. BindingValueObserver snapshots path segments at construction while StyleTriggerEvaluator reads Converter dynamically. Thus whole-graph immutability must be read as structural definition immutability, not transitive immutability of arbitrary referenced objects; no post-seal Binding mutation parity was established. This is a pre-existing binding-description scope limitation, not a new inferred Microsoft behavior. Documentation clarification requested.

Setter.ValidateSeal explicitly rejects Data.Binding even for object-typed dependency properties and rejects unfreezable Freezable values. It validates DP values via IsValidValue before publication. These are explicit interim limitations, not silently installed expression literals. A frozen literal is shared intentionally.

## Lifetime and evidence limits

Definitions and collections retain definitions/owning Style, not consuming elements. StyleTriggerEvaluator retains one consuming element and owned subscriptions; Detach marks it retired before disposing subscriptions, clears its collections, ignores late callbacks, and preserves original setup failures. Existing TriggerTests exercise local precedence, replacement, binding context replacement, source notification detachment, implicit-style reparenting and actual ControlTemplate named targets. No new GC weak-reference lifetime proof was found in this slice, so no such claim is made.

Reviewed worker runtime record 024: unchanged Microsoft-reference fixture SHA before/after `26799267352ef30db5f527b69e27313e5619afe0a1af9df52ca6827189dcd396`, marker43 and actual SDK XAML widths42/84/42, sealed graph true. This is execution through the portable loader, not native Windows execution. Reviewed final full run033: 1070 passed, 2 failed, 0 skipped (1072 total); both failures are the newly added object DataContext retry assertions. These are unresolved gate failures at this snapshot; later repaired runs must be preserved separately. No independent build/runtime rerun was performed due parent compiler/memory constraints.

## Initial disposition

Core compatibility design is substantive and narrow. Do not freeze or commit until the named style-trigger validation issue is resolved and all final gates pass. Preserve failed attempts and append final review evidence rather than replacing this snapshot.
