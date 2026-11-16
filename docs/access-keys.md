# Access keys, default buttons and cancel buttons

RPF processes access keys as WPF does. `AccessKeyManager` is ported from WPF's `AccessKeyManager.cs`.

## How a key is processed

- The access key manager of each UI thread observes `InputManager.PostProcessInput`.
- When an unhandled `TextInput` arrives, its text is matched against the registered access keys. If the event has no text, its system text is used instead.
- An unhandled `KeyDown` of Enter is matched as `"\r"`, and Escape as `"\u001B"`.
- Keys are case-insensitive and must be a single text element.
- The element that received the input defines the scope. `AccessKeyPressed` is raised on it, and a handler can set `Scope`. Otherwise the scope is the element's presentation source.
- For each registered element in that scope, `AccessKeyPressed` is raised to find its target. The element must be visible and enabled.
- If one target matches, it receives `OnAccessKey` with `IsMultiple` false. If several match, the target after the focused one receives it with `IsMultiple` true, so repeated presses move focus through them.
- `ProcessKey` returns true when more targets match after the one it invoked.
- As in WPF, a letter typed while focus is on an element that does not take text, such as a button, invokes an access key without Alt. Set `CoreCompatibilityPreferences.IsAltKeyRequiredInAccessKeyDefaultScope` to require Alt.

## Controls

| Control | Behaviour |
|---|---|
| `UIElement` | `OnAccessKey` focuses the element. |
| `ButtonBase` | Becomes the target of access keys inside it. It is clicked, or only focused when `IsMultiple` is true. |
| `CheckBox`, `RadioButton` | Focus, then toggle or check. |
| `Button.IsDefault` | Registers Enter. `IsDefaulted` is true while focus is in the same scope, on an element that does not accept Enter (`KeyboardNavigation.AcceptsReturn`). |
| `Button.IsCancel` | Registers Escape. A cancel button without a command executes the window's dialog cancel command, which sets `DialogResult` to false for a window opened with `ShowDialog`. |
| `Label` | Its `Target` becomes the target of its access key. |
| `GroupBox` | Moves focus to its first element. |
| `TabItem` | Selects the tab. A tab that is not selected is the scope of the access keys of its content. |
| `Menu` | The scope of its items' access keys unless Alt is held. |
| `ContextMenu` | The scope of its items' access keys. |
| `MenuItem` | Clicks a leaf or opens a header. An open header is the scope of its submenu. |

`TextBoxBase.AcceptsReturnProperty` is `KeyboardNavigation.AcceptsReturnProperty` with an added owner, as in WPF.

## Native input

- A character that a host reports with Alt held, and without Control (Control with Alt means AltGr), is staged as system text. Text boxes ignore system text, and the access key manager uses it.
- On macOS, Option arrives as Alt and is used to type characters, so text typed with it stays text.

## RPF differences

- WPF uses the active window as the scope when no element is given. RPF uses the window that holds keyboard focus.
- An element that no presentation source presents uses the root of its visual tree as its scope, so access keys also work in trees that are not shown. `IsAltKeyRequiredInAccessKeyDefaultScope` applies only to presentation sources, as in WPF, so it does not affect such trees.
- Access key underlines (`ShowKeyboardCues`) do not yet follow the Alt key.

## Verification

Tested on Linux (`AccessKeyInputTests`, `AccessKeyManagerTests`, `AccessKeyWindowInputTests`). Not verified on Windows or macOS.
