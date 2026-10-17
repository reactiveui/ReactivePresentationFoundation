# Focus eligibility and control contracts

Keyboard focus is shared by `UIElement` and `ContentElement` through `Keyboard.Focus(IInputElement)`. A candidate must be focusable, enabled through its participating ancestry, and visible through its containing visual chain. An ineligible request leaves the current selection intact; `Keyboard.Focus(null)` clears it. `Focus()` reports the selection after callbacks, so a reentrant redirect can make an element's `Focus()` return `false`.

## Eligibility changes and dispatcher timing

Changing `Focusable`, `IsEnabled`, or `Visibility` schedules a coalesced reevaluation at `DispatcherPriority.Input`. The focused element can remain selected and report `IsKeyboardFocused == true` immediately after the mutation. When the operation runs, it checks the current selection and current ancestry, moves to the nearest eligible content or visual ancestor, or clears focus if none qualifies.

Restoring eligibility before processing preserves focus without a loss notification. A later explicit focus request, including a clear, takes precedence: the queued operation evaluates the selection that exists when it executes. An element disabled in its own focus-gained handler can therefore remain the returned selection until dispatcher processing repairs it.

For example, after focusing a child of a focusable `Border`, setting the child’s `IsEnabled` to `false` leaves it selected synchronously. Processing its dispatcher moves focus to that border if the border and its ancestors remain eligible. If the border itself is disabled, recovery skips its subtree and searches farther upward.

Content ancestry follows `ContentOperations` parent associations into the containing visual chain. It does not supply a general logical-tree bridge. See [ContentElement keyboard focus](content-element-focus.md) for the input interface, supported content associations, and transfer failure policy. Its general discussion of eligibility reevaluation should be read with the queued property-change timing described here.

## Detachment, gestures, and reentrancy

Detachment has immediate cleanup semantics. Removing a visual subtree cancels pointer interactions and reevaluates focus while a detach suppression scope prevents callbacks from reacquiring focus inside the still-removed subtree. Attachment also reevaluates focus after the parent change commits. This differs from queued repair after an eligibility-property mutation.

Disabling or hiding an ancestor cancels pointer gestures synchronously even though keyboard recovery is queued. Cleanup attempts the remaining phases after a callback throws and preserves the first exception. Focus transfer generation checks preserve a newer reentrant selection instead of allowing an older transfer to overwrite it. These contracts do not promise rollback of committed parent or property changes.

## Control defaults, traversal, and tab content

Focus defaults come from dependency-property metadata, allowing styles and local values to override them. `Control`, `Button`, `ContentControl`, and `TextBox` default to focusable; structural elements such as `Border`, `Grid`, and `ContentPresenter` do not. Individual controls can override the control default: `Label`, `ProgressBar`, and `UserControl` are nonfocusable. Clearing a button’s local `Focusable = false` restores its metadata default.

Forward Tab and Shift+Tab traverse eligible visual stops. Content elements can receive explicit focus but are not discovered as visual Tab stops. Hidden retained tab content cannot receive focus through its containing visual chain; header navigation skips disabled and collapsed tabs. This does not implement `FocusManager`, focus scopes, `KeyboardNavigation` attached properties, custom `TabIndex`/`IsTabStop`, `MoveFocus`, or `PredictFocus`.

## Property ownership and rendering

`Control.BackgroundProperty` shares `Panel.BackgroundProperty`; control border properties share the corresponding `Border` identities. Explicit metadata supplied for an unrelated additional owner copies an unspecified registration default without inheriting that owner's callbacks and framework flags. When a base type already owns the property, additional-owner metadata merges through that inherited owner. Duplicate metadata registration for the same type is rejected.

`Control.Padding` accepts negative and nonfinite values permitted by its property contract. Its metadata affects parent measurement; the default composition content path also invalidates its own measurement when padding changes. Border thickness validation rejects negative or nonfinite components. Shared property identity does not imply identical metadata flags on every owner.

`TextBox` supplies its own border and padding metadata. Measurement includes each inset; rendering offsets and clips text, caret, and selection inside the content rectangle; pointer hit testing subtracts the same top and left insets. Asymmetric borders render as separate edges. These are managed layout/rendering contracts, not evidence of operating-system text services or native window focus integration.

## Validation boundary

The independent actual-product run on .NET **10.0.13** passed **115 tests, with zero skipped**: the initial 102 cases plus 13 additional cases. Whole changed executable members reached **346/346 lines (100%)** and **149/150 branches (99.333%)**, passing the 98% line and branch gates. Complete changed static constructors include their partial-file field initializers; the remaining uncovered branch stays in the denominator. These figures are selected-member coverage, not whole-class or whole-suite coverage.

Execution used the frozen six-module actor and its matching PDB/source closure. It does not establish that every later workspace edit or current main was executed. In particular, the later `Panel` content-property attribute addition belongs to a different source identity. The [sealed evidence record](validation/focus-eligibility-2026-10-17/README.md) retains the verified archive, hashes, frozen sources and reproduction inputs. Its 115-test execution belongs to the private fixture; the portable fixture was compiled separately.

The earlier [keyboard focus parity receipt](validation/keyboard-focus-2026-10-17/README.md) records an upstream physical platform matrix and sample builds. Those historical results are not a new local physical-platform rerun, and their whole-Keyboard coverage numbers do not replace the selected-member result above. No native Rust build or new windowed execution is claimed here.
