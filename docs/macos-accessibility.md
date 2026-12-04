# macOS accessibility (NSAccessibility)

RPF serves the automation peer tree of a window to VoiceOver and the other assistive technologies of macOS through `NSAccessibility`. It uses the same platform-neutral core as the [Linux AT-SPI bridge](linux-atspi.md): `RPF.Accessibility` mirrors the `AutomationPeer` tree into a node table (`NodeStore`) and reports changes to an `IAccessibilityBackend`. The macOS backend answers the questions of AppKit from that table and turns the changes into `NSAccessibilityPostNotification` calls.

No application code is needed. A window of the Cocoa host serves its tree as soon as it has a native window.

## Parts

| Part | Where | Role |
| --- | --- | --- |
| Rules | `src/RPF.Platform/Platforms/macos-keys/MacAccessibility*.cs` | Plain C# that compiles on every platform and is tested on Linux: role and subrole, label, title, help, value, state, frame, hit test, actions, text ranges, notification plan, the backend and the tree. |
| Cocoa | `src/RPF.Platform/Platforms/macos/MacAccessibility*.cs`, `MacContentView.Accessibility.cs`, `MacWindow.Accessibility.cs`, `MacNativeWindowBackend.Accessibility.cs` | The `NSAccessibilityElement` subclass, the bridge that owns the elements and posts the notifications, and the content view overrides. These compile only for the `net11.0-macos` target. |
| Seam | `INativeAccessibilityBackend`, `PlatformWpfWindow.Accessibility.cs` | A window hands its WPF `Window` to a backend that implements the interface when its native window exists, and releases it when the window is disposed. The Wayland and Windows backends do not implement it. |

## How it works

- One tree per window. `MacAccessibilityTree` builds a `NodeStore` and a `TreeMirror` whose only root is the peer of that window (`MacWindowRootSource`). It is built the first time AppKit asks the content view for `accessibilityChildren`, `accessibilityHitTest:` or `accessibilityFocusedUIElement`, which happens only while an assistive technology runs, so a window nobody inspects pays nothing. A request from another thread than the UI thread does not build it and answers as if the window had no accessible children.
- The `NSWindow` is the window element. The content view returns the children of the window node (the nodes at the top of the window), answers `accessibilityHitTest:` with the deepest node under the point (the later sibling wins, as it is drawn on top) and `accessibilityFocusedUIElement` with the focused node. The application root and the window node are represented by the content view and the `NSWindow`, so window activation and lifetime are left to AppKit.
- One `MacAccessibilityElement` per node, created lazily the first time AppKit or a notification asks for it and stored in the node's tag, so it is released with the node. The element keeps only the id of the node (slot and generation) and asks the table for every answer; an element that VoiceOver still holds after its node went away answers as an empty `AXUnknown` element and ignores requests.
- Selectors an element cannot honour are refused through `isAccessibilitySelectorAllowed:`: an element that offers no action refuses `accessibilityPerformPress`, an element without a range refuses increment and decrement, an element without text refuses the text selectors.

## Mapping

| Mirror | NSAccessibility |
| --- | --- |
| Button, header item | `AXButton`; split button `AXMenuButton` |
| CheckBox | `AXCheckBox`; value 1 when on, 2 when mixed, 0 when off |
| RadioButton, TabItem | `AXRadioButton`; value 1 when checked or selected |
| Tab | `AXTabGroup` |
| Edit | `AXTextField`; multi-line `AXTextArea`; password `AXTextField` with subrole `AXSecureTextField` and a value of bullets; Document `AXTextArea` |
| Text | `AXStaticText`, its text as the value |
| ComboBox | `AXComboBox` |
| List, ListItem | `AXList` with subrole `AXContentList`; `AXRow` with subrole `AXTableRow` (also DataItem) |
| Tree, TreeItem | `AXOutline`; `AXRow` with subrole `AXOutlineRow` |
| DataGrid, Table | `AXTable` |
| Menu, MenuBar, MenuItem | `AXMenu` inside a menu, `AXMenuBar` at the top; `AXMenuBarItem` below a menu bar, `AXMenuItem` below a menu |
| Slider, ProgressBar, ScrollBar, Spinner, Thumb | `AXSlider`, `AXProgressIndicator`, `AXScrollBar`, `AXIncrementor`, `AXValueIndicator`; value, minimum and maximum from the range |
| Hyperlink, Image, ToolBar, ToolTip, Separator | `AXLink`, `AXImage`, `AXToolbar`, `AXHelpTag`, `AXSplitter` |
| Window | `AXWindow` with subrole `AXStandardWindow` or `AXDialog` |
| Heading flag | `AXHeading` |
| Everything else | `AXGroup` |

The name is the title (`accessibilityTitle`) for buttons, check boxes, radio buttons, menu items, links and windows, as AppKit does, and the label (`accessibilityLabel`) for every other role except static text, whose text is its value. The description is the help (`accessibilityHelp`) and the automation id the identifier. Enabled, focused, selected and expanded follow the state set of the node; orientation follows the horizontal and vertical states.

## Geometry

Peer bounds are relative to the window, with y growing downward, in points. The frame (`accessibilityFrame`) adds the offsets of the ancestors up to the window and places the result in the content view, flipping y against its height; AppKit supplies the position of the content view on the screen (`convertRectToScreen:`), so a moved window or a second display needs no bookkeeping. The frame in parent space (`accessibilityFrameInParentSpace`) is measured from the bottom of the parent. Hit testing inverts the conversion.

## Actions and selection

- `accessibilityPerformPress` runs the first offered action of click, toggle, select and expand or collapse.
- `accessibilityPerformShowMenu` opens a combo box, menu button, menu item or element with a popup; it succeeds without a request when the popup is already open.
- `accessibilityPerformIncrement` and `accessibilityPerformDecrement` move a writable range by its small change, or a tenth of its span when it has none, clamped to the range. Setting `accessibilityValue` with a number sets the range, with a string replaces the text of an editable element.
- `accessibilitySelectedChildren` lists the children of a selection container that are selected; a container that offers selection can be told which children to select.
- Setting `accessibilityFocused` to true moves the keyboard focus to the node.
- All requests run on the UI thread through the requests of the mirror, as on Linux.

## Text

Elements whose peer exposes text answer `accessibilityNumberOfCharacters`, `accessibilityStringForRange:`, `accessibilitySelectedText`, `accessibilitySelectedTextRange` (the selection, or an empty range at the caret), `accessibilityVisibleCharacterRange` (the whole text), `accessibilityInsertionPointLineNumber`, `accessibilityLineForIndex:`, `accessibilityRangeForLine:` and `accessibilityRangeForIndex:` (two code units for a surrogate pair). Ranges count UTF-16 code units, as `NSRange` does. `setAccessibilitySelectedTextRange:` selects through the peer.

## Notifications

The mirror reports each refresh of a node and the backend posts, each at most once and in this order: title changed (name), layout changed (role), moved and resized (bounds), value changed (value, text, check state), selected text changed (caret, selection), row expanded or collapsed, and selected children changed (posted on the parent). A new child posts created on itself and layout changed on its parent; a removed child posts destroyed. A focus move posts `AXFocusedUIElementChanged` on the focused node. A peer notification (`RaiseNotificationEvent`) posts `AXAnnouncementRequested` with the message and a priority of 50 for ordinary processing or 90 for the important kinds. `NSAccessibilityPostNotification` is called on the UI thread.

## Not covered

- Rotors, custom actions, `accessibilityRoleDescription` and `accessibilityUnits` are not provided; AppKit supplies default role descriptions.
- `accessibilityVisibleCharacterRange` is the whole text, because the mirror holds no scroll position.
- `accessibilityFrameForRange:` and `accessibilityRangeForPosition:` need glyph positions, which the mirror does not hold.
- Rows of a table are reported as `AXRow` children of the table, not as `AXColumn` or `AXCell` structures; `NSAccessibility` table attributes (rows, columns, cells) are not provided.
- Top-level windows other than the one of the native window (popups, which are separate hosts) serve their own tree only when their host attaches one.
- `AutomationInteropProvider.ReturnRawElementProvider` is unrelated to this bridge and is still not implemented.

## Measurement and verification

None of the Cocoa code was run. The macOS workload is not installed on the development machine, so the sources under `Platforms/macos` were compiled against the `Microsoft.macOS` reference assembly of net10.0 (the reference package, not the macOS workload and not for `net11.0-macos`), which checks the names and types of the `NSAccessibilityElement` and `NSView` members but not the registration with the Objective-C runtime or any runtime behaviour. The rules were exercised on Linux against hand-built node tables, a fake requests object, a recording poster and a real window with a tree built on a dispatcher thread; the tests are `MacAccessibility*Tests` in `tests/RPF.Platform.Tests`. Whether VoiceOver reads the tree as intended, how it treats the content view as a container, and the timing of notifications were not observed.

Verified on Linux. Not verified on Windows or macOS.
