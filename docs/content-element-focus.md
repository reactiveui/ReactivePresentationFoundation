# ContentElement keyboard focus

`ContentElement` now implements the current partial `IInputElement` contract and participates in managed keyboard focus alongside `UIElement`. Set `Focusable = true`, then call `Focus()` or `Keyboard.Focus(content)`. `Focusable` defaults to false and `IsEnabled` to true. `IsKeyboardFocused` is a read-only dependency property published by the keyboard manager; ordinary dependency-property writes cannot set it.

Content supports typed `KeyDown`, `KeyUp`, `TextInput`, `MouseWheel` and `PreviewMouseWheel` subscriptions and their routed-event identities. Keyboard events share the keyboard manager's identities, wheel events add ContentElement ownership, and TextInput currently shares `UIElement.TextInputEvent`. Focus notifications use the existing GotKeyboardFocus/LostKeyboardFocus routed events and current argument model; this does not add the canonical typed keyboard-focus event/device hierarchy or full WPF text-composition ownership.

## Focus contract and eligibility

`Keyboard.Focus(IInputElement)` and `Keyboard.FocusedElement : IInputElement` use the canonical public types and effective nullability from WindowsDesktop **10.0.13**. Null clears focus. The return value is the selection after callbacks; `ContentElement.Focus()` returns whether that element still holds it. This replaces the former UIElement-only Keyboard signatures: callers compiled against those old RPF signatures must rebuild. Unsupported custom `IInputElement` implementations are rejected before selection changes.

A content focus attempt checks the consecutive ContentElement parent prefix, then the first UIElement and its visual ancestor chain. The target must be focusable, content ancestors enabled, and UIElement ancestors enabled and visible. Every participating object must belong to the current dispatcher; cycles and unsupported terminal parents reject the request before selection changes. An unparented eligible ContentElement can hold managed focus, but has no window input recipient until associated with a visual tree. This traversal follows [ContentOperations](content-operations.md) associations and visual parents; it supplies no PresentationFramework logical-tree bridge.

Parent association retains its separate acceptance policy: assigning an unfocused child an arbitrary object, foreign-thread parent or cycle still stores that identity. Reparenting focused content commits the parent first and then reevaluates focus. An invalid association clears stale focus through the normal transfer path; a foreign ancestor can also cause that reevaluation to throw. A callback failure does not roll back the committed association.

Changes to focusability, enabled state, visibility and parentage reevaluate the current selection. Detach cleanup temporarily blocks the removed subtree from reacquiring focus. Nested scopes, copied or stale tokens and cross-thread disposal preserve the owning scope; reattaching the subtree during a callback permits it to become eligible again. Disposed scopes release retained roots. The retained suite measures zero managed allocations for 4,096 warmed scope begin/dispose operations, not for all focus operations.

## Callback and failure policy

Transfers publish loss before gain. Property callbacks and routed handlers can redirect focus, detach or disable a candidate, or throw. Generation checks stop an older request from publishing stale notifications after a callback starts a newer request. The manager retains the first callback exception while attempting the remaining reconciliation, then rethrows that same failure.

A failed loss-property publication gets one bounded retry while the request still owns the transition. If mutation is persistently denied and the previous element still reports focused, the transfer aborts and restores the previous selected pointer. That previous selection can be ineligible after the callback's changes: this is an explicit limitation of persistent mutation denial. Cleanup does not bypass WindowsBase property callbacks or force a hidden property write. A target that never acquires its focus property is cleared when its request remains current.

## Framework and Rust consumers

Actual PresentationFramework popup code retains an `IInputElement` as its previous focus, resolves the owning window through the content prefix, and restores content focus when the popup closes. Retained-tab presentation checks the same containing visual chain when hiding or replacing content, so inactive content cannot keep normal eligible focus.

The Rust platform's managed input path resolves content to a visual root before delivering key and committed-text packets. A focused ContentElement receives the event itself; a different window cannot claim it. Host keyboard recipient selection also uses the containing visual chain, and deactivation clears focus belonging to that root. Tab navigation still enumerates visual UIElement descendants only. It can move away from content focus, but does not discover ContentElements as Tab stops.

## Evidence and compatibility limits

The focused actual-product run and independent root rerun each pass **12/12 tests**, with **156/159 changed executable lines (98.113%)** and **150/152 reported branches (98.684%)** against the 98% gate. Their unfiltered coverage reports are separate and are not merged. Native popup creation and two cleanup-catch lines remain uncovered and included. The declaration-only IInputElement file has no executable source sequence points in the actual actor PDBs; its executable percentage is N/A, supported by retained PDB/source evidence rather than an exclusion.

Selected WindowsDesktop 10.0.13 metadata matches **35/35 declarations and effective NRT**, including the three routing method flags left open in the historical routing snapshot. An unchanged caller built only against genuine WindowsDesktop references executes successfully against RPF. The interface itself remains **12 of 66 genuine member declarations**: remaining input members, typed focus events, device hierarchy and text-owner behavior prevent a full WPF compatibility claim. Reference method bodies were neither executed nor inspected; native Windows behavior remains unverified.

Strict root product builds completed with zero warnings and errors: PresentationCore **36.53 s**, PresentationFramework **61.04 s**, Wpf.Skia **10.95 s** and Rust platform **22.89 s**. Product sources and dependencies were pinned; execution copies and DLL/PDB identities were independently checked before collection, during instrumentation and after exact restoration. See the [validation instructions and retained evidence](../validation/ContentFocus/README.md) for scope, raw reports, build logs and hash guards. The Rust claims here concern actual managed Rust-platform assemblies and headless host seams, not a native Rust build or windowed execution.

The separate [17:39 hourly regression receipt](validation/hourly-regression-2026-10-16-1739/report.md) records **2,822/2,822 tests** and two successful headless samples. ContentFocus was not complete at that receipt boundary; those hourly results do not establish this feature's completion or replace its focused evidence.
