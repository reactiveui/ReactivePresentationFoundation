# Routed event handler information

`System.Windows.RoutedEventHandlerInfo` pairs a delegate with its handled-event
preference. It is a public, non-readonly value type in `PresentationCore` with
read-only `Handler` and `InvokeHandledEventsToo` properties. Its constructor that
accepts a delegate and preference is internal; consumers can create the default
value, whose handler is null and preference is false.

Typed and object `Equals`, `==` and `!=` compare delegate value equality and the
preference. Distinct delegate instances with equal invocation lists can compare
equal. `GetHashCode` uses `ValueType.GetHashCode`; callers should not depend on a
particular numeric hash. The type declares no interfaces or public constructor.
Its reference signature is unannotated; nullability metadata does not promise
that `Handler` is non-null.

## Internal invocation

The internal `InvokeHandler(object target, RoutedEventArgs routedEventArgs)`
checks eligibility once: invoke when the arguments are unhandled or the stored
preference is true. A stored `RoutedEventHandler` invokes directly, bypassing the
arguments' virtual hook, base validation and invocation boolean. Other delegates
enter the arguments' internal two-argument bridge, which invokes the protected
virtual `InvokeEventHandler` on the original arguments instance. This bridge is
internal access to an overridable hook, not a new public invocation API.

Overrides receive the original delegate and target and may own dispatch. If
they call base, unadapted base validation requires a handler, target and event;
non-`RoutedEventHandler` fallback uses `DynamicInvoke` and retains reflection
exception wrapping. A typed override can invoke its typed delegate directly and
propagate its callback exception unchanged. The struct's direct routed-delegate
path itself permits a null target or missing event; null arguments fail when
eligibility is read. A default handler can be skipped for handled arguments,
but an eligible default handler reaches the virtual/base null-handler check.

Existing route registrations continue using their three-argument adapters and
do not store or dispatch through this struct. Their snapshots, per-invocation
eligibility and custom adapter behavior remain separate. See
[routed event arguments](routed-event-arguments.md) for the adapter boundary and
exception behavior. The private invocation flag adds no `UserInitiated`, mark,
clear or setter-security behavior.

## Authority and verification status

The implementation adapts MIT-licensed WPF source pinned to commit
`4726a1a94599e1c2aa090f5326e2ca930f016c7d`. The strict PresentationCore
build passed, and a fresh exact public/protected metadata comparison against
both 10.0.13 reference and runtime assemblies passed. The focused actual-product
suite passed 10/10. Root measured 45/45 changed executable lines and 18/18
branches covered across this entire new struct and the changed argument ranges.
One historical content routing test had a stale method-flag assertion; its
corrected rerun passed 14/14. Source
correspondence and Linux execution do not
establish genuine Windows runtime behavior. The
[validation record](../validation/RoutedEventDispatchV3152/README.md) retains the
authority, hashes and verification boundary.
