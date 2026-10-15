# Independent Binding review — initial snapshot

Read-only review of `/dev/shm/rpf-setbinding-compatibility/source`; no builds, product edits, Browser/Servo changes, or Microsoft implementation-body inspection. Exact source snapshot and initial audited DLL identities are in source-snapshot-01.json. Source repairs are in progress, so that source snapshot is not asserted to match the earlier audited product.

## Supported core public metadata

Executed the worker's existing metadata-only DeclarationAudit executable against the actual pinned Microsoft 10.0.13 PresentationFramework/WindowsBase/System.Xaml reference DLLs and the built candidate assemblies. Independent outputs are reference-*.json and candidate-initial-*.json. Initial PresentationFramework candidate SHA-256: cb000b8603a77cc4b0729301052a7a716b0201e5bd06642bea20dfdbb47f8348.

Supported type kinds and bases align: BindingBase is abstract MarkupExtension; Binding is inheritable BindingBase; BindingExpressionBase is abstract Expression and implements IWeakEventListener; BindingExpression is sealed and derives it. BindingBase/BindingExpressionBase/Expression expose no public or protected constructor, matching selected reference declarations. MarkupExtension has its protected constructor and abstract ProvideValue; BindingBase seals the override. Supported public method flags, signatures and existing constructor parameter names inspected so far match. Binding.DoNothing is the matching public static readonly Object field, not a property facade.

Two metadata/source details were sent to the worker: existing FrameworkElement.GetBindingExpression names its parameter property whereas Microsoft names it dp (ordinary WPF named-argument compatibility); BindingExpression does not redundantly declare IWeakEventListener in its own interface row, although the base supplies the actual interface and casts work. IDisposable/Refresh are documented RPF extensions. Broader Binding/common validation/WeakEventManager features are explicitly absent; no complete type parity claim is made.

The obsolete typed DP SetBinding overloads are absent, allowing ordinary Binding arguments to resolve to WPF's BindingBase entry point and BindingExpressionBase return rather than an RPF-specific more-specific overload. This deliberately requires rebuilding old RPF callers, including callers of the removed get_DoNothing property. The separately retained string-named extension has no matching WPF dependency-property overload ambiguity.

## Real behavior and scope

BindingBase holds and applies actual fallback/null/string-format options in the existing single-source engine. BindingExpressionBase retains real parent/target/property identities and owner-thread detached state; concrete update overrides perform actual transfers. Expression is used for real lifecycle state, not only an empty inheritance marker. Source notifications enter IWeakEventListener and validate sender ownership; unknown managers return false, while WPF WeakEventManager implementations remain an explicit gap.

Fallback handles UnsetValue from absent/null source context or intermediate path owners, then uses explicit fallback or actual DP metadata default. DoNothing suppresses target transfer; conversion skips unavailable/do-nothing sentinel values; null replacement occurs after conversion; StringFormat applies after conversion for string targets. Invalid converter/type/validation and malformed format recovery are explicit documented gaps. Missing CLR path-member lookup still throws before fallback; worker was asked to explicitly disclose that additional path-error recovery gap or implement it rather than describe every unavailable path as supported. Post-use definition mutation remains unverified and is not claimed.

ProvideValue queries the real target service, attaches through the actual SetBinding engine and returns the installed expression; unsuitable context returns the definition. The bounded fixture proves this direct service flow. Generic consumer behavior remains unproved: DP SetValue is not Expression-aware, so a consumer that calls SetValue(dp, ProvideValue(...)) can reject the returned expression for a typed property or replace binding with a literal on an object property. The SDK compiler uses its existing dedicated binding code path. This is a generic-consumer scope observation sent to root, not an assertion about undocumented Microsoft attachment timing.

## Concrete lifetime findings awaiting final repairs/gates

Root identified and worker negatively reproduced Dispose aborting after a throwing source removal, retaining the target subscription and LostFocus handlers. Worker added real producer removal, actual target property-store subscriber counts, actual typed routed-event registration counts, reentrant Dispose and exact first-error assertions. Source repair captures and clears targetSubscription before producer callbacks, attempts every owned release, and preserves first ExceptionDispatchInfo. Final compiled proof remains pending.

Independent source review found transfer reentry: a converter can clear/rebind during Convert, retiring the old expression, which originally continued and published its stale result over the replacement. Worker is reproducing and adding checks after user callbacks before publication/source writes.

A related observer issue was sent for reproduction: during a multi-segment UpdateTarget refresh, a user path getter can clear the binding and return a child; ResolvePath originally proceeds to the next segment and subscribes the disposed observer again. An entry-only _disposed guard does not protect continuation after user callbacks. Also flagged the related pre-map construction edge: source getters/event registration can reenter attachment before _bindings.Add, producing a duplicate-key failure after the uninstalled candidate subscribed unless ownership cleanup handles that failure.

These findings are derived from local code and requested real subscription/value/identity tests, not inferred Microsoft runtime timing. Final approval requires evidence for resolved blockers, final product metadata and coherent rebuilt dependent closure.
