# ContentElement routed-event delivery

Commit `a29f6f79` adds real `ContentElement.AddHandler` overloads, `RemoveHandler` and `RaiseEvent` in PresentationCore. A content-origin route follows the identities stored by [ContentOperations](content-operations.md) through consecutive ContentElements. On reaching a UIElement it continues through consecutive UIElement visual parents. Bubble delivers from origin outward, Tunnel reverses that route, and Direct delivers only at the origin.

An arbitrary DependencyObject parent ends the route; a visual parent that is not a UIElement also ends it. There is no PresentationFramework logical-tree bridge or reverse visual-to-content bridge. UIElement-origin raises retain their visual-only route. These boundaries do not establish full WPF content routing or full `IInputElement` compatibility.

Every participating node passes `VerifyAccess`, and reference-identity cycle detection completes before any routed handler or UIElement input hook executes. Direct routes do not inspect ancestors. Parent association itself still accepts arbitrary identities and cycles. Add/remove/raise also verify origin ownership; rejected operations leave registrations intact.

## Dispatch and registration policy

The complete route and each node's class and instance arrays are captured before dispatch. Tree changes, registration and removal during callbacks do not alter that active raise; a subsequent or nested raise captures the updated state. Class snapshots are taken per element, so concurrent registry publication is not a globally atomic route snapshot. At a UIElement, the existing input hook runs first if unhandled, followed by class handlers from derived type to base type and then instance handlers. ContentElements deliver class handlers then instance handlers.

Eligibility is evaluated before every invocation-list entry. Ordinary handlers run when `Handled` is false; `handledEventsToo` registrations run either way. Setting or clearing Handled affects later calls without stopping traversal or replaying a skipped hook. Sender is the route node; Source defaults to the origin, and OriginalSource retains the initial source identity. The original delegates reach the protected virtual argument dispatch path, preserving typed/custom adapters and exception identity.

ContentElement registration for a registered event accepts its exact HandlerType or RoutedEventHandler. Synthetic events use the existing void/object-sender/RoutedEventArgs-derived-argument adapter policy. UIElement's broader existing public admission policy is preserved; the stricter content rule is not a new UIElement rule. Duplicate and multicast registrations retain order. ContentElement removal validates ownership and nulls, then removes the last contiguous matching original invocation sequence. A nonnull unsupported or mismatched removal may do nothing; this is candidate policy, not a verified native differential.

Same-argument nested raises preserve route-depth guards: changing RoutedEvent to a different identity is forbidden while routing, and allowed after the outermost raise ends. `finally` cleanup restores routing state after handler or source-notification failure. Keyboard modifier preparation and existing UIElement keyboard hooks remain active on mixed routes.

## Evidence and compatibility limits

The retained actual-product suite and root rerun each pass **14/14 tests**. The root changed-code gate passes **81/81 executable lines and 74/74 branches** at the **98%** threshold. An ASTRA read-only review reported no defect. These focused results do not imply whole-product coverage or native Windows behavioral equivalence.

Selected declarations and effective nullability were compared with WindowsDesktop reference pack **10.0.13**. Three-argument AddHandler matches exactly. Other selected signature, parameter and NRT data match, with **three explicit method-flag/interface gaps**: two-argument AddHandler, RemoveHandler and RaiseEvent are ordinary public nonvirtual C# methods, whereas WPF declares final virtual new-slot methods for interface implementation. Full IInputElement compatibility is neither claimed nor simulated. The later [ContentElement keyboard focus work](content-element-focus.md) closes those three method-flag/interface gaps in its selected metadata comparison; the `a29f6f79` evidence above remains the historical snapshot.

An unchanged caller compiled against the genuine references executes against the actual product DLL. Native Windows PresentationCore execution is blocked on this Linux host; reference method bodies were not executed or inspected. The build, dependency pins, raw coverage and reproduction instructions are in the [validation record](../validation/ContentElementRouting/README.md).
