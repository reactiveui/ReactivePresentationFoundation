# Dependency-property invalidation

`DependencyObject.InvalidateProperty(DependencyProperty dp)` re-evaluates a property's effective value using the existing portable refresh pipeline. The method is public and nonvirtual, accepts the canonical named argument `dp`, and preserves the reference API's nullable-Unknown parameter contract.

```csharp
owner.SetValue(MyOwner.ValueProperty, 40);
owner.Ceiling = 20;
owner.InvalidateProperty(dp: MyOwner.ValueProperty);
// Effective value: 20. The accepted raw local value remains 40.
```

Refresh reselects the accepted precedence-layer value, retains an accepted current modifier, evaluates the existing animation overlay, applies metadata coercion, and publishes through the existing guarded notification scopes. A read-only property's identifier can request this effective refresh; its authorization key is still required to assign or clear its raw local value. Refresh of a default or inherited value creates no fabricated local assignment.

Installed binding, resource, style and inheritance owners remain installed. Binding modes and their existing transfer rules continue to govern source updates. The portable method refreshes the property's accepted source state; it introduces no additional external-provider requery policy. Resource and parent changes continue through their existing producers. Child `Freezable.Changed` notifications retain their same-reference synthetic notification behavior; a child's internal mutation is not newly classified as replacement of its owner's property source.

Nested accepted work on the same owner/property retains the existing publication authority. An obsolete enclosing candidate cannot replace that accepted effective value. Rejected work and unrelated owner/property work retain their existing behavior. Callback exceptions propagate through the established cleanup and first-error rules, with no new retry. Mutable refresh follows existing owner-thread and frozen/reserved `Freezable` restrictions; null input raises `ArgumentNullException` for `dp`.

The implementation adds one forwarding member and reuses nonvirtual `CoerceValue`'s full source-resolution and effective-publication path. It adds no object fields, extra publication phase, eager per-owner state or work to ordinary cached reads. Measured warmed invalidation allocates 48 bytes for the existing lexical phase; depth16/64 allocate 768/3072 bytes. Those are post-only measurements because the method was absent before this change. Existing constructor/read/coercion/current allocation controls remain 120/0/48/104 bytes. These allocation observations do not establish a CPU speed improvement.

Public metadata matches the canonical member's flags, parameter identity, effective nullability, defaults and modifiers. RPF additionally emits `NullableContextAttribute(0)` on this method to carry nullable-Unknown inside its annotated class; raw custom-attribute metadata is therefore explicitly qualified rather than asserted identical. Native Windows/macOS execution and undocumented native exception/provider ordering remain separate validation work.

The source, caller, metadata, lifetime, allocation and regression receipts are described in [the validation record](validation/dependency-property-invalidation/REPORT.md).
