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

### Stage 3b, RichTextBox shows the composition

- `RichTextBox.Ime.cs` is the editor of `ImeCompositionRouter` for a rich text box, as `TextBox.Ime.cs` is for a text box. On start the
  preedit replaces the selection, on update it replaces the composition range, on completion the filtered result (`AcceptsReturn` and
  `AcceptsTab`) replaces it, and the caret goes where the input method reports it, as `ImmComposition.UpdateCompositionText` does.
- `FrameworkRichTextComposition.CompositionStart` and `CompositionEnd` are the range of the composing text (the selection at start)
  while the start, update and preview events are raised; `ResultStart` and `ResultEnd` are the range of the composition in the
  `TextInput` event, which covers the committed text after the editor inserted it, so a handler reads the result between them.
- `TextInputStart`, `TextInputUpdate` and `TextInput` are raised in the order of WPF. A handler that handles the start or update event,
  or changes the document, ends the composition.
- The whole composition is one undo unit: the undo states that the edits of the composition push are merged into the state from before
  it started. A change of the document by someone else, an undo, a new document, a pointer press and losing focus end the composition.
- The composition is underlined under its clusters like in `TextBox`. The caret rectangle follows the caret (focus, selection changes,
  layout), the text around the caret is reported without the composition, and a request to delete text around the caret is applied.
- `InputMethod.IsInputMethodEnabled`, `IsInputMethodSuspended`, `PreferredImeState`, `InputScope` and `IsReadOnly` control the backend.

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

- No Windows TSF backend (IMM32 only), no X11 (XIM/IBus) backend. The Windows and macOS backends compile and their decoding is unit tested on
  Linux, but they were never run against a real input method. See below.
- `RichTextBox` does not edit formatting for a composition: the composition text takes the formatting that typed text would get.
- The dead key and Alt-numpad parts of `TextCompositionManager` are not ported: RPF has no raw text input report that feeds them.
- `zwp_text_input_v3` has no clause styles, so on Wayland the whole preedit text is drawn as "being input" (dotted).
- Reconversion (`TextStore.QueryRangeOrReconvertSelection`), the TSF display attribute providers and speech/handwriting are not
  implemented.

## Stage 5, Windows (IMM32)

- `WindowsNativeWindowBackend.TextInput.cs` implements `INativeTextInputBackend`; `WindowsWindow.TextInput.cs` is the window part and
  `ImeCompositionDecoder` (pure C#, tested on Linux with recorded message sequences) decodes the messages. The window procedure
  handles `WM_IME_STARTCOMPOSITION`, `WM_IME_COMPOSITION` and `WM_IME_ENDCOMPOSITION` and does not pass them to `DefWindowProc`, so
  no `WM_CHAR` or `WM_IME_CHAR` follows. `ImmContextReader` reads `GCS_COMPSTR`, `GCS_RESULTSTR`, `GCS_CURSORPOS` and `GCS_COMPATTR`
  with `ImmGetCompositionStringW` (`LibraryImport`, so it is Native AOT compatible).
- A message that has a result and a composition string queues the commit first, then the preedit, as `ImmComposition` handles them.
  An attribute becomes a clause style (`ATTR_INPUT` input, `ATTR_TARGET_CONVERTED` target converted, `ATTR_CONVERTED` and
  `ATTR_FIXEDCONVERTED` converted, `ATTR_TARGET_NOTCONVERTED` target not converted, `ATTR_INPUT_ERROR` error). The cursor of the
  input method is the caret only next to text that is being typed, as `ImmComposition.RecordCaretOffset` decides.
- `WM_IME_SETCONTEXT` clears `ISC_SHOWUICOMPOSITIONWINDOW`, so the input method draws no composition window of its own, only its
  candidate window. `SetTextInputCursorRectangle` calls `ImmSetCompositionWindow` (`CFS_FORCE_POSITION`) and `ImmSetCandidateWindow`
  (`CFS_EXCLUDE` around the caret) and again when a composition starts. `SetTextInputEnabled` calls `ImmAssociateContextEx`
  (`IACE_DEFAULT` to enable, no context to disable); a password purpose disables it; a new top-level window starts disabled.
- `ResetTextInput` calls `ImmNotifyIME(NI_COMPOSITIONSTR, CPS_CANCEL)`: the host has already completed the composition with its
  preedit text, so the input method must not send that text again as a result.
- `SetTextInputSurroundingText` returns the unsupported status: IMM32 has no surrounding text (TSF would).
- Not verified: this code was written from the documentation of IMM32 and the upstream WPF source and never ran on Windows, with or
  without a real input method.

## Stage 6, macOS (`NSTextInputClient`)

- `MacContentView` is the content view of every Cocoa window. It adopts `NSTextInputClient` (`[Adopts]` and `[Export]` selectors, so
  that no binding signature has to match) and forwards `insertText:replacementRange:`, `setMarkedText:selectedRange:replacementRange:`,
  `unmarkText`, `doCommandBySelector:`, `hasMarkedText`, `markedRange`, `selectedRange`, `validAttributesForMarkedText`,
  `attributedSubstringForProposedRange:actualRange:`, `firstRectForCharacterRange:actualRange:` and `characterIndexForPoint:` to
  `MacTextInputState`, which is pure C# and tested on Linux.
- `MacWindow.KeyChanged` gives key down events without Control or Command to `NSTextInputContext.HandleEvent` while the input method
  is enabled. Marked text swallows the key and its characters (the notifications carry the text); text inserted by the input method
  keeps the key event and arrives as a commit instead of characters; a command (arrows, return) keeps the key event and no text.
- `setMarkedText` queues a preedit whose caret is the selection and whose clauses come from the underline attribute (thick means the
  clause being converted). `insertText` queues a commit. `unmarkText` accepts the marked text as final text, so it queues a commit.
  A replacement range that covers the caret becomes a deletion around the caret before the commit (the accent menu of a held key).
  `firstRectForCharacterRange` answers with the caret rectangle in screen coordinates.
- `ResetTextInput` forgets the marked text in the state and calls `discardMarkedText` on the input context.
- Not run on macOS. The macOS backend was compiled on Linux against the `Microsoft.macOS` 26.0 reference assembly for net10.0
  (the NuGet reference pack, without the workload), so the AppKit member names are checked. Whether the `[Adopts]` registration
  makes AppKit hand the view an input context, and the behaviour of real input methods, are unverified.

## Not done

- X11 (XIM or IBus): a Linux X11 backend next to `WaylandNativeWindowBackend` in `src/RPF.Platform.Linux`, queuing the same events.

## Deviations from WPF

- `TextBox` and `RichTextBox` have their own editing code, not `TextEditor`, so `TextEditorTyping` and `ImmComposition` are ported as
  `ImeCompositionRouter` (flow and order), `TextBox.Ime.cs` and `RichTextBox.Ime.cs` (editing), not as the same classes.
- The router, `ITextInputWindowHost`, `ImePreeditRun`, `ImePreeditStyle` and `TextInputPurpose` are RPF additions.
- A commit without a composition raises `PreviewTextInput`/`TextInput` only, where `ImmComposition` raises a start event with the
  result as composition text first.
- The text of a `TextBox` contains the composition text while composing, so a binding with `PropertyChanged` sees it, as in WPF.

Verified on Linux (unit tests with fakes, not a real compositor with a real input method). Not verified on Windows or macOS.
