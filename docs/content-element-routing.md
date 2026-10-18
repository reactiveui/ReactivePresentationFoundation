# ContentElement routed-event delivery

Commit `a29f6f79` adds real `ContentElement.AddHandler` overloads, `RemoveHandler` and `RaiseEvent` in PresentationCore. A content-origin route follows the identities stored by [ContentOperations](content-operations.md) through consecutive ContentElements. On reaching a UIElement it continues through consecutive UIElement visual parents. Bubble delivers from origin outward, Tunnel reverses that route, and Direct delivers only at the origin.

An arbitrary DependencyObject parent ends the route; a visual parent that is not a UIElement also ends it. There is no PresentationFramework logical-tree bridge or reverse visual-to-content bridge. UIElement-origin raises retain their visual-only route. These boundaries do not establish full WPF content routing or full `IInputElement` compatibility.

Every participating node passes `VerifyAccess`, and reference-identity cycle detection completes before any routed handler or UIElement input hook executes. Direct routes do not inspect ancestors. Parent association itself still accepts arbitrary identities and cycles. Add/remove/raise also verify origin ownership; rejected operations leave registrations intact.

## Dispatch and registration policy

The complete route and each node's class and instance arrays are captured before dispatch. Tree changes, registration and removal during callbacks do not alter that active raise; a subsequent or nested raise captures the updated state. Class snapshots are taken per element, so concurrent registry publication is not a globally atomic route snapshot. At a UIElement, the existing input hook runs first if unhandled, followed by class handlers from derived type to base type and then instance handlers. ContentElements deliver class handlers then instance handlers.

Eligibility is evaluated before every invocation-list entry. Ordinary handlers run when `Handled` is false; `handledEventsToo` registrations run either way. Setting or clearing Handled affects later calls without stopping traversal or replaying a skipped hook. Sender is the route node; Source defaults to the origin, and OriginalSource retains the initial source identity. Matching custom/typed registrations deliver their original delegates through the protected virtual argument hook. Compatibility delegates and delegates whose types differ from a registered event's HandlerType use the adapter directly. Registration adapters preserve callback exception identity; the separate unadapted fallback retains reflection wrapping. See [routed event arguments](routed-event-arguments.md).

ContentElement registration for a registered event accepts its exact HandlerType or RoutedEventHandler. Synthetic events use the existing void/object-sender/RoutedEventArgs-derived-argument adapter policy. UIElement's broader existing public admission policy is preserved; the stricter content rule is not a new UIElement rule. Duplicate and multicast registrations retain order. ContentElement removal validates ownership and nulls, then removes the last contiguous matching original invocation sequence. A nonnull unsupported or mismatched removal may do nothing; this is candidate policy, not a verified native differential.

Same-argument nested raises preserve route-depth guards: changing RoutedEvent to a different identity is forbidden while routing, and allowed after the outermost raise ends. `finally` cleanup restores routing state after handler or source-notification failure. Keyboard modifier preparation and existing UIElement keyboard hooks remain active on mixed routes.

## Evidence and compatibility limits

The original `a29f6f79` actual-product suite and its historical root rerun each
passed **14/14 tests**. Its historical changed-code gate passed **81/81 executable
lines and 74/74 branches** at the **98%** threshold; an ASTRA read-only review
reported no defect. In the current routed-handler integration, the first
regression rerun passed **13/14** because an older test still required all four
selected methods to be nonvirtual. That expectation predates `IInputElement`
implementation. The corrected assertion checks the genuine flags; its fresh
strict build and **14/14** rerun passed. See the
[new validation record](../validation/RoutedEventDispatchV3152/README.md).
These focused results do not imply whole-product coverage or native Windows
behavioral equivalence.

The original `a29f6f79` metadata comparison recorded three method-flag gaps.
Later [ContentElement keyboard focus work](content-element-focus.md) implemented
`IInputElement` and closed those gaps. Current selected metadata for the four
methods is byte-identical across candidate, genuine 10.0.13 reference and
runtime extracts. Two-argument `AddHandler`, `RemoveHandler` and `RaiseEvent`
are public final virtual new-slot methods; three-argument `AddHandler` is public
and nonvirtual. Every selected reference parameter has `Unknown` read/write
nullability. This selected comparison does not claim complete `IInputElement`
compatibility or whole-type metadata equivalence.

An unchanged caller compiled against the genuine references executes against the actual product DLL. Native Windows PresentationCore execution is blocked on this Linux host; reference method bodies were not executed or inspected. The build, dependency pins, raw coverage and reproduction instructions are in the [validation record](../validation/ContentElementRouting/README.md).
