# Input method composition

RPF turns the preedit and commit notifications of a native input method into the WPF composition events
(`PreviewTextInputStart`, `TextInputStart`, `PreviewTextInputUpdate`, `TextInputUpdate`, `PreviewTextInput`, `TextInput`) and shows
the composition inside `TextBox`. In WPF this is `TextStore` (Text Services Framework) and `ImmComposition` (IMM32) feeding
`TextCompositionManager`; RPF ports the event pipeline and the `ImmComposition` flow and puts a small native contract where WPF
has the Windows input method APIs.

## What works

### Stage 1, composition events in PresentationCore

- `TextComposition`, `TextCompositionManager` and `TextCompositionEventArgs` follow WPF: the `Stage` state machine
  (`None`, `Started`, `Done`) with its `ArgumentException`s, `AutoComplete` (the three-argument constructor completes
  automatically, as in WPF), `Complete()`, and the `Text`, `CompositionText`, `SystemText`, `ControlText` and
  `SystemCompositionText` split.
- `StartComposition`, `UpdateComposition` and `CompleteComposition` stage the preview event in the input pipeline of the
  `InputManager`; the bubbling event follows when the preview event is not handled, and an automatic composition completes
  after its `TextInputStart` event. They return whether the input was handled, as WPF does.
- `InputManager` creates the `TextCompositionManager` that follows its pipeline.

### Stage 2, platform contract and dispatcher

- `RPF.Platform.INativeTextInputBackend` (internal) is the contract next to `INativeWindowBackend`: `SetTextInputEnabled`,
  `SetTextInputCursorRectangle`, `SetTextInputSurroundingText`, `ResetTextInput` and `NextTextInputEvent`. The notifications are
  `NativeTextInputEvent` values: preedit (text, caret, optional clause styles), commit and delete-surrounding-text. Positions are
  UTF-16 code units, rectangles are client pixels.
- `RPF.Presentation.ImeCompositionRouter` (public, RPF addition) turns the notifications into one `TextComposition` on the
  focused element: the first preedit starts it, later preedits update it, a commit completes it with the committed text, an empty
  preedit without commit completes it with an empty text (what `ImmComposition` does when a composition is cancelled). A commit
  without a composition is raised as one plain `PreviewTextInput`/`TextInput` of the whole text, which keeps the path of committed
  scalars. A handled start or update event, or `Complete()` from a handler, drops the composition and resets the input method.
- `WindowInputDispatcher.DispatchTextInput` feeds the router; `PlatformWpfWindow` implements the new public
  `RPF.Presentation.ITextInputWindowHost` and drains `NextTextInputEvent` after the ordered input packets.
- The dispatcher now stages only the `PreviewTextInput` event for committed scalars; the `TextCompositionManager` stages the
  `TextInput` event behind it, as in WPF. A handled preview event no longer reaches `TextInput`.

### Stage 3, TextBox shows the composition

- On start the composition text replaces the selection, on update it replaces the composition range, on completion the filtered
  result replaces it, as `ImmComposition.UpdateCompositionText` does. The caret goes where the input method reports it.
- `FrameworkTextComposition.CompositionOffset`/`CompositionLength` are the range of the composing text before each start or update
  (the selection at start); `ResultOffset`/`ResultLength` are the range that the result replaces.
- The result honours `MaxLength`, `CharacterCasing`, `AcceptsReturn` and `AcceptsTab` as `TextEditor._FilterText` does; the preedit
  text is not filtered. `IsReadOnly` and a disabled control take no composition.
- The whole composition is one undo unit. `TextChanged` is raised for every change of the text, so for the start, each update and
  the completion.
- The composition is underlined: dotted for text being input or converted, solid for the clause being worked on, thick for the
  converted target clause, none for an error clause (the `TF_LS_*` styles that `ImmComposition.SetCompositionAdorner` picks).
- Losing keyboard focus, a pointer press and a programmatic `Text` change complete the composition through
  `ITextInputWindowHost.ResetTextInput`; the preedit text is kept as result, as `CPS_COMPLETE` does.
- The caret rectangle (window coordinates) is reported on focus, on every selection change and after every layout pass. The text
  around the caret (without the composition) is reported on focus and on selection and text changes.
- `InputMethod.IsInputMethodEnabled`, `IsInputMethodSuspended`, `PreferredImeState` (`Off`) and `IsReadOnly` enable or disable the
  backend for the focused text box; `InputMethod.InputScope` selects the content purpose. `PasswordBox` has
  `IsInputMethodEnabled` false, as in WPF.
- A request of the input method to delete text around the caret is applied by `TextBox` (not while composing).

### Stage 4, Wayland

- `zwp_text_input_manager_v3` and `zwp_text_input_v3` in `src/RPF.Wayland/Protocol`, and `WaylandTextInput`, which keeps the state of
  each surface, sends it (`enable`, `set_surrounding_text`, `set_text_change_cause`, `set_content_type`, `set_cursor_rectangle`,
  `commit`) when the surface has text input focus, and applies the pending `preedit_string`, `commit_string` and
  `delete_surrounding_text` on `done` in the order of the protocol (delete, commit, new preedit). Byte offsets are converted to
  UTF-16 and the surrounding text is cut to 4000 bytes around the cursor.
- A `done` with a serial that differs from the commit count is applied as well, as the protocol demands; nothing is sent in
  response.
- `WaylandNativeWindowBackend` implements `INativeTextInputBackend`; cursor rectangles are divided by the surface scale.

## What does not work

- `RichTextBox` has no composition editor. Its `FrameworkRichTextComposition` is created and the events are raised, but the preedit
  text is not shown and committed text arrives as plain text input.
- No Windows (IMM32/TSF) and no macOS (`NSTextInputClient`) backend, no X11 (XIM/IBus) backend. See below.
- The dead key and Alt-numpad parts of `TextCompositionManager` are not ported: RPF has no raw text input report that feeds them.
- `zwp_text_input_v3` has no clause styles, so on Wayland the whole preedit text is drawn as "being input" (dotted).
- Reconversion (`TextStore.QueryRangeOrReconvertSelection`), the TSF display attribute providers and speech/handwriting are not
  implemented.

## Where the other backends go

- Windows: `src/RPF.Platform/Platforms/windows/WindowsNativeWindowBackend.TextInput.cs` implements `INativeTextInputBackend`. The
  window procedure handles `WM_IME_STARTCOMPOSITION`, `WM_IME_COMPOSITION` (`ImmGetCompositionStringW` with `GCS_COMPSTR`,
  `GCS_RESULTSTR`, `GCS_CURSORPOS`, `GCS_COMPATTR`, mapped to `ImePreeditRun` styles) and `WM_IME_ENDCOMPOSITION` and queues
  `NativeTextInputEvent` values; `WM_IME_SETCONTEXT` clears `ISC_SHOWUICOMPOSITIONWINDOW`. `SetTextInputCursorRectangle` calls
  `ImmSetCompositionWindow` and `ImmSetCandidateWindow`, `SetTextInputEnabled` calls `ImmAssociateContextEx`, `ResetTextInput`
  calls `ImmNotifyIME(NI_COMPOSITIONSTR, CPS_COMPLETE)`.
- macOS: `src/RPF.Platform/Platforms/macos/MacNativeWindowBackend.TextInput.cs` and the view of `MacWindow.cs` implement
  `NSTextInputClient`: `setMarkedText:selectedRange:replacementRange:` queues a preedit (underline attributes become runs),
  `insertText:replacementRange:` a commit, `unmarkText` an empty preedit; `firstRectForCharacterRange:` answers with the cursor
  rectangle; `ResetTextInput` calls `discardMarkedText` and `invalidateCharacterCoordinates` on the input context.
- X11 (XIM or IBus): a Linux X11 backend next to `WaylandNativeWindowBackend` in `src/RPF.Platform.Linux`, queuing the same events.

## Deviations from WPF

- `TextBox` and `RichTextBox` have their own editing code, not `TextEditor`, so `TextEditorTyping` and `ImmComposition` are ported as
  `ImeCompositionRouter` (flow and order) and `TextBox.Ime.cs` (editing), not as the same classes.
- The router, `ITextInputWindowHost`, `ImePreeditRun`, `ImePreeditStyle` and `TextInputPurpose` are RPF additions.
- A commit without a composition raises `PreviewTextInput`/`TextInput` only, where `ImmComposition` raises a start event with the
  result as composition text first.
- The text of a `TextBox` contains the composition text while composing, so a binding with `PropertyChanged` sees it, as in WPF.

Verified on Linux (unit tests with fakes, not a real compositor with a real input method). Not verified on Windows or macOS.
