# Animation publication authority

Existing `Animatable` animation operations now share the dependency-property publication attempt that covers their application callbacks. A newer accepted animation attachment, replacement, removal or clock state prevents an older attempt for the same owner/property from publishing over it. Rejected work and accepted work on another owner/property preserve the original attempt.

This includes callbacks from origin reads, virtual animation type/value methods, validation and coercion. A nested `HandoffBehavior.Compose` can change the current clock list; an obsolete evaluation stops before advancing that enumerator or visiting another detached clock. Original exceptions thrown by the currently executing callback still propagate.

Accepted state remains accepted when a later refresh fails. The effective cache can legitimately retain its previous value until another explicit refresh consumes the new source. For example, failed replacement can retain cached20 while a later `CoerceValue` reads the accepted new clock40. The older outer coercer must not overwrite that cache with its own25. There is no automatic retry, exception masking or additional public time notification.

Clock state acceptance occurs before the protected time callback and subsequent public handlers. Only live engine bindings with the exact clock and actual owner/property storage membership participate. Weak ownership continues to let discarded targets collect while another target shares the same clock.

Animation remains an overlay above an accepted `SetCurrentValue` modifier. Removing the animation reveals that current base. Cloning, freezing, dispatcher ownership and shutdown follow the existing engine contracts. The internal bridge uses the existing lexical phase and requires the executing owner thread and exact TLS head for cleanup; it adds no dependency-object or clock fields, second TLS chain, owner map or token wrapper. It adds a strong-name-qualified `PresentationCore` friend declaration and internal helpers, with unchanged public/protected metadata and nullability.

The callback continuation check preserves the existing true fallback when the RPF protected `EvaluateEffectiveValue` extension is manually invoked without a publication frame. These results establish the covered RPF public producer behavior on Linux. Genuine callers are compiled against WPF public reference assemblies; native Windows WPF and macOS execution are unverified.

The [frozen validation report](validation/animation-authority-bridge/REPORT.md) records 344 WindowsBase, 1,594 Presentation and 161 Skia passes, exact source/product/actor guards, genuine/current-SDK caller pairs and allocation observations. Its actual retained-brush test produces alpha204 at opacity0.8 after accepted composition and alpha64 at opacity0.25 after rejected handoff. Before the continuation fix those accepted inner pixels were already correct, but the obsolete outer enumerator still threw.
