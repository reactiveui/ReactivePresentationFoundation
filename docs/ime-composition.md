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
- The composition is underlined as `CompositionAdorner` of WPF draws it (`ImeCompositionUnderline`): a dotted line for text being input or converted,
  a solid line for the unconverted clause being worked on, a bold solid line for the converted target clause, and no line for a clause in error or a
  clause that the input method fixed (the `TF_LS_*` styles that `ImmComposition.SetCompositionAdorner` picks). The thickness, the dots and the gap
  that each clause leaves at its ends are ratios of the height of the text, as in WPF. A line is drawn with the foreground of the control where WPF
  draws it black.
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
- The composition is underlined like in `TextBox`: one line for each clause on each line of text. The caret rectangle follows the caret (focus, selection changes,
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

### Stage 4b, IBus (Linux)

- `IBusTextInput` in `src/RPF.Platform.Linux/IBus` is an IBus client over D-Bus (`RPF.Linux.DBus`, Tmds.DBus.Protocol). It finds the
  bus from `IBUS_ADDRESS` or from the address file `$XDG_CONFIG_HOME/ibus/bus/<machine-id>-<host>-<display>` (`IBusAddress`, which
  follows `ibus_get_socket_path`), creates one input context (`CreateInputContext`) for the process with the capabilities preedit text,
  focus and surrounding text, and moves its focus (`FocusIn`/`FocusOut`) to the surface whose control takes composition.
- IBus parses match rules itself and rejects the unquoted values that Tmds.DBus writes (`MatchRuleInvalid`), so the client registers its signal
  handlers without a rule and adds the quoted rules for its input context and for `GlobalEngineChanged` with `AddMatch` itself.
- `WaylandNativeWindowBackend` uses it when `RPF_IM_MODULE` is `ibus`, when `GTK_IM_MODULE` is `ibus`, or when the compositor has no
  `zwp_text_input_manager_v3`; `RPF_IM_MODULE=wayland` keeps the compositor input method (`LinuxInputMethodChoice`). The client starts on
  the first text input request and connects in the background; until it is connected, and when no daemon answers, keys go to the window
  as before.
- `WaylandClient.KeyFilter` (an `IWaylandKeyFilter`) receives every key with its keysym, evdev code and modifier mask before the window. A
  key of the surface that has the input context is sent with `ProcessKeyEvent` and held in `IBusEventQueue`; a key that the engine does
  not use reaches the window in its original order with the notifications, a key that it uses is dropped (as GTK does), and a key with no
  answer after 3 seconds reaches the window. The simple engine of IBus uses the presses of a compose sequence and not their releases, so
  the releases reach the window. The engine handles keys in order and sends the signals of a key before its answer, so a
  notification that arrives while keys wait goes after the oldest waiting key and before the keys typed later. `ForwardKeyEvent` reaches the
  window as a key. The answers and signals are decoded on the receive loop of the D-Bus connection; the window thread is woken and takes
  them in its next pass, and nothing waiting for the client start resumes on that loop.
- `UpdatePreeditText`, `ShowPreeditText`, `HidePreeditText`, `CommitText` and `DeleteSurroundingText` become the `Preedit`, `Commit` and
  `Delete` notifications of `NativeTextInputEvent`, so `ImeCompositionRouter` raises the same WPF composition events as on Windows and
  Wayland. The IBus attributes give the clause styles (`IBusText`): a background or foreground colour marks the target clause, an error
  underline an input error and any other underline the text being input. Positions in Unicode scalars are converted to UTF-16.
- The cursor rectangle (`SetCursorLocationRelative` and `SetCursorLocation`), the surrounding text with cursor and anchor
  (`SetSurroundingText`) and the purpose and hints (`ContentType`, with the GTK values) are sent for the focused surface. A password
  purpose disables the input method for the control.
- The open state is the global engine of the daemon (`GlobalEngine`, `GlobalEngineChanged`): an engine whose name does not start with
  `xkb:` is open. It is reported as a `ModeChanged` notification with only the open status. IBus has no conversion or sentence mode of
  its own; engines publish them as properties, which a client gets only with the property capability that takes them away from the IBus
  panel, so they are not read back.
- XIM is not written: RPF has no X11 window backend, and XIM needs an X11 connection and window to exchange client messages. The IBus
  client does not depend on the display server.

### Dead keys and Alt-numpad

- `TextCompositionManager` follows WPF for the characters that a host reports (`RPF.Presentation.TextInputReports.ProcessText`, an RPF
  addition that stands for the raw text input report of WPF). The accent of a dead key (`InputPacket.DeadTextCommitted`, kind 4) starts a
  `DeadCharTextComposition`; the next character completes it with a `PreviewTextInputUpdate`/`TextInputUpdate` pair that carries the composed
  text, and then `PreviewTextInput`/`TextInput`. The key that follows a dead key is reported as `Key.DeadCharProcessed` with the real key in
  `DeadCharProcessedKey`. A control character after a dead key ends the composition without text (WPF raises control text; RPF hosts do not
  report control characters), and losing the activation of the window ends it with an empty text.
- Windows reports `WM_DEADCHAR` as the accent. Wayland reports the `dead_*` keysyms of the keymap (`DeadKeys.SpacingAccent`) and combines the
  accent with the next character with Unicode normalization (`DeadKeys.TryCompose`: an accent and a space type the accent, an accent and a
  letter that Unicode does not combine type both), because `xkb_state_key_get_utf32` reports no text for a dead key and RPF does not use the
  compose tables of libxkbcommon. macOS composes dead keys in `NSTextInputContext`, so they arrive as marked text.
- The Alt-numpad entry of WPF is ported as the state machine of `TextCompositionManager`: Alt starts the entry, the numeric keypad digits enter a
  decimal number (a leading zero selects the default code page), the keypad plus and dot select the hexadecimal Unicode and code page entry when
  `EnableHexNumpad` is set, a key release of Alt makes the text, and the character that the host reports completes the composition (a
  different character cancels it). The keys are recognised by identity (`Key.NumPad0` to `Key.NumPad9`, `Key.Add`, `Key.Decimal`, which the
  Windows and Wayland hosts now report through new host key codes 57 to 68), not by scan code, so the keypad with NumLock off (which reports
  navigation keys) is not an entry. The entry is on by default on Windows only (`TextInputReports.IsAltNumpadEnabled`), because the
  completing character comes from the keyboard driver of Windows. The code page text uses `Encoding.GetEncoding` with the code page provider
  instead of `MultiByteToWideChar`, and the OEM code page is that of the current culture instead of `GetOEMCP`.

### Input method state and content hints

- A focused `TextBox` or `RichTextBox` reports `ITextInputWindowHost.SetTextInputMode` (an RPF addition, a default interface method, so existing
  hosts are unchanged) on focus and whenever `PreferredImeState`, `PreferredImeConversionMode`, `PreferredImeSentenceMode`, `InputScope`,
  `IsInputMethodEnabled`, `IsInputMethodSuspended` or the state of `InputMethod.Current` changes. A control that has no preference uses
  `InputMethod.Current.ImeState`, `ImeConversionMode` and `ImeSentenceMode`. `PreferredImeState` `Off` still disables the input method for
  the control (see the deviations).
- The hints are derived from the control: multiline from `AcceptsReturn`, spellcheck from `SpellCheck.IsEnabled`, hidden text and sensitive
  data for a password or PIN scope, Latin for URL and e-mail scopes. `InputScope` now selects the purposes Name (the `Personal*` names),
  Date, Time and Pin besides the existing ones.
- Wayland sends the hints and the purpose with `zwp_text_input_v3.set_content_type` (`WaylandTextInput.SetContentHints`); it has no input
  method state, so the conversion and sentence modes are not sent. Windows applies the open status and the conversion and sentence modes
  with `ImmSetOpenStatus` and `ImmSetConversionStatus` (`NativeTextInputMode` converts the WPF values to the `IME_CMODE_*` and
  `IME_SMODE_*` bits). macOS has no equivalent and ignores the request.
- Windows answers `WM_IME_REQUEST` with `IMR_RECONVERTSTRING` (the selection, from the surrounding text of the focused control, as the
  composition and target range of the `RECONVERTSTRING`; no answer without a selection) and `IMR_DOCUMENTFEED` (the text before the caret), and
  accepts `IMR_CONFIRMRECONVERTSTRING` (`ImeReconversion`). The composition that the input method starts then replaces the selection. On
  Wayland the input method reads the selection from the cursor and anchor of `set_surrounding_text`, which `WaylandTextInput` sends in UTF-8
  offsets.

### Input method state read back

- A change that the user makes in the input method reaches `InputMethod.Current` through `InputMethodServices.ReportState` (an RPF
  addition in PresentationCore). `WindowInputDispatcher.DispatchTextInput` handles the `NativeTextInputEventKind.ModeChanged` notification
  of the backend, converts the native bits with `NativeTextInputMode.StateValue`, `ConversionValues` and `SentenceValues` (the inverse of
  `ConversionBits` and `SentenceBits`; Alphanumeric when neither the native nor the Katakana bit is set, as `InputMethod.ImeConversionMode`
  reads it, and sentence mode None when no bit is set) and sets only the values the notification carries, so `StateChanged` is raised
  for each changed value. While a state is being reported, `TextBox` and `RichTextBox` do not send their own preference back to the
  window, so the state of the user is not overridden.
- Windows: `WM_IME_NOTIFY` with `IMN_SETOPENSTATUS`, `IMN_SETCONVERSIONMODE` or `IMN_SETSENTENCEMODE` is decoded by `ImeModeNotification`
  (pure C#, reads the input context through `IImeModeReader`) and queued by `WindowsWindow.ImeNotify`; the message still goes to
  `DefWindowProc`. With the TSF text store (below) the three compartments of the keyboard give the same notification.
- macOS: `NSTextInputContext.KeyboardSelectionDidChangeNotification` is observed by `MacInputSourceObserver` and maps to the open status
  (an input source that is not ASCII capable is open); the conversion and sentence modes have no equivalent.
- Wayland: only the open state, and only as an approximation. `zwp_text_input_v3` has no input method state, no conversion mode and no
  sentence mode, so `ImeConversionMode` and `ImeSentenceMode` keep the values the application set. What the protocol does show is whether
  an input method is attached: it answers the `enable` of a surface with a `done` event. `WaylandTextInput` marks a surface open on the
  first `done` while the state it sent is enabled, and closed when the state is disabled (`SetEnabled(false)`, `PreferredImeState` `Off`),
  reset or when the surface loses text input focus; `TryTakeStateChange` hands each change out once. The backend reports it as a
  `ModeChanged` notification that carries only the open status, so `InputMethod.ImeState` becomes `On` or `Off` and `StateChanged` is
  raised for `ImeState` alone. A compositor that answers every enabled surface with `done`, input method or not, reports `On` for all of
  them; a compositor that sends `done` only when an input method is bound reports the real attachment. This was only run against a
  scripted compositor.
- `PreferredImeState` `Off` and `IsInputMethodEnabled` `false` disable the input method for the focused control: Windows
  `ImmAssociateContextEx` with no context, macOS no marked text, Wayland `zwp_text_input_v3.disable`. `On` opens it on Windows with
  `ImmSetOpenStatus`; macOS and Wayland cannot open an input method from the application.

### Configuration dialogs

- `InputMethod.CanShowConfigurationUI`, `CanShowRegisterWordUI`, `ShowConfigureUI` and `ShowRegisterWordUI` use the
  `IInputMethodService` that the platform registers with `InputMethodServices.Register` (RPF additions). `PlatformInputMethodService`
  implements it over `INativeInputMethodUiBackend` and finds the window of the element (or of the focused element).
- Windows: true when the keyboard layout is an input method editor (`ImmIsIme`); `ImmConfigureIME` with `IME_CONFIG_GENERAL` and
  `IME_CONFIG_REGISTERWORD` (a `REGISTERWORD` with the text). A text service that is not an IME layout (a TSF-only TIP) answers false,
  because the `ITfFnConfigure` function of its provider is not called.
- macOS and Wayland: false, and the show methods do nothing. Neither platform has a dialog of the input method that the application can show.

### Text Services Framework text store (Windows, off by default)

- The switch `RPF.Platform.UseTextServicesFramework` (an `AppContext` switch) turns it on. When it is off, or when creating the thread
  manager or the document fails, only IMM32 is used.
- `TsfTextStore` implements `ITextStoreACP` and `ITfContextOwnerCompositionSink` as manual vtable COM objects over `ComCallable`
  (`ComClient`, `TsfClient` call the other side through function tables; no built-in COM interop, so it is Native AOT compatible). One
  object offers both interfaces with a shared reference count. `Win32TsfApi` creates the thread manager (`CLSID_TF_ThreadMgr`),
  `Win32TsfDocument` creates the document, the context (the store is its owner) and associates it with the window on focus.
- `TsfTextStoreModel` mirrors the text around the caret that the control reports (`SetTextInputSurroundingText`), the selection and the
  composition range. It answers `RequestLock`, `GetSelection`, `SetSelection`, `GetText`, `SetText`, `QueryInsert`,  `InsertTextAtSelection`, `GetEnd`, `GetTextExt` (the caret rectangle for any range) and `GetScreenExt`; write requests during a read lock are
  granted when the read lock call returns (`TS_S_ASYNC`). Edits leave as the existing notifications: a Preedit with the clauses and the caret
  while composing, a Commit when the composition ends (an empty range cancels it), a Delete and a Commit for text that the text
  services insert next to the caret, for example the result of a reconversion.
- Display attributes: `Win32TsfDocument.ReadRuns` reads `GUID_PROP_ATTRIBUTE` of the context with the edit cookie of its creation
  (as `TextStore` does) and maps `TF_DISPLAYATTRIBUTE` like the WPF adorner draws it: solid bold line to target converted, solid line to
  target not converted, dot, dash and squiggle to input (dash and squiggle are drawn dotted, because the text controls draw no other
  line), no line to fixed text. Colours are not used.
- Reconversion: `TsfSession.QueryReconversion` asks `ITfFnReconversion` (`QueryRange`, `Reconvert`) for the selection; the
  window offers it as `WindowsWindow.ReconvertSelection`. No keyboard shortcut or context menu calls it yet.
- The compartments `GUID_COMPARTMENT_KEYBOARD_OPENCLOSE` and the two input mode compartments are written for the preferred state and
  read back through an `ITfCompartmentEventSink`.
- Limits: edits that the text services make away from the caret are mirrored only and corrected by the next report of the control (no
  notification for them); `GetFormattedText`, embedded objects and attributes return not implemented; one sink per store. Reads of the
  display attributes and reconversion use the edit cookie of the context creation instead of an edit session.
- Not verified: never run against a real text service. The vtable calls are tested through function tables with a fake sink on Linux.

## What does not work

- The Windows TSF text store is off by default (IMM32 is the default), and there is no XIM client. The Windows and macOS backends compile and their
  decoding is unit tested on Linux, but they were never run against a real input method. See below.
- The IBus client was run against an in-process fake daemon and against a real `ibus-daemon` 1.5.29 with the `xkb:us::eng` engine (compose
  sequences), not with a converting engine such as Anthy or libpinyin, and not inside a real Wayland session. A key held during an IBus
  composition does not repeat, keys that wait for an answer when the focus moves are dropped, and keys redirected to a hosted child window
  are not sent to IBus.
- `RichTextBox` does not edit formatting for a composition: the composition text takes the formatting that typed text would get.
- `zwp_text_input_v3` has no clause styles, so on Wayland the whole preedit text is drawn as "being input" (dotted).
- The TSF colours and the dash and squiggle line styles of a clause, speech and handwriting are not implemented; reconversion through TSF has no
  keyboard shortcut or menu entry. IMM32 reconversion is answered (see below); no other host reconverts.
- Wayland and IBus read back only the open state (`InputMethod.ImeState`, see above); `ImeConversionMode` and `ImeSentenceMode` are not read back,
  and `ShowConfigureUI` and `ShowRegisterWordUI` show nothing on Wayland and macOS.

## Composition classes and what a TSF host adds

`FrameworkTextComposition` (`Complete`, `ResultOffset`, `ResultLength`, `CompositionOffset`, `CompositionLength`) and
`FrameworkRichTextComposition` (`ResultStart`, `ResultEnd`, `CompositionStart`, `CompositionEnd`) have every public member of WPF 11.0.0;
`FixedDocumentTypesPublicSurfaceTests` pins the list. None of the nine members needs Windows: they read a range that the editor stores
(`SetCompositionPositions`, `SetResultPositions`, and for the `TextBox` the offset variants), and the portable composition events of
`ImeCompositionRouter` fill it, so the members work from the Wayland, IMM32 and macOS backends alike.

- `Complete()` records the request, as WPF does, and does not call `TextComposition.Complete`. WPF's `TextStore` then ends the composition
  with `ITfContextOwnerCompositionServices.TerminateComposition` (`FrameworkTextComposition.CompleteCurrentComposition`); `ImmComposition`
  and RPF stop applying the composition when the flag is set after a start or update event. RPF's router finishes the composition with
  the preedit text as result and resets the native input method (`ITextInputWindowHost.ResetTextInput`).
- The offsets and positions are cached when the editor sets them, so they do not move with later document changes; the positions keep
  the gravity WPF gives them (backward at the start, forward at the end).
- A real TSF host (`TextStore`, not written) adds three things that no portable code can supply: the composition ranges come from the
  `ITfCompositionView` of the text services context instead of from the editor, `Complete()` terminates the composition inside the
  text service (so that the service stops its own state), and the display attribute providers and reconversion run through the same
  context. `FrameworkTextComposition.CompleteCurrentComposition` and `GetCurrentCompositionView` are internal in WPF and have no
  portable equivalent.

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
- `SetTextInputSurroundingText` returns the unsupported status of IMM32, which has no surrounding text; the TSF text store keeps the text.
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

- XIM: an X11 input method client needs an X11 window backend, which RPF does not have. IBus (stage 4b) serves X11 input method users whose
  daemon is IBus.

## Deviations from WPF

- `TextBox` and `RichTextBox` have their own editing code, not `TextEditor`, so `TextEditorTyping` and `ImmComposition` are ported as
  `ImeCompositionRouter` (flow and order), `TextBox.Ime.cs` and `RichTextBox.Ime.cs` (editing), not as the same classes.
- The router, `ITextInputWindowHost`, `ImePreeditRun`, `ImePreeditStyle` (with `FixedConverted`), `TextInputPurpose`, `TextInputHints`,
  `TextInputMode` and `TextInputReports` are RPF additions.
- `PreferredImeState` `Off` disables the input method for the control, where WPF closes it and lets the user open it again.
- A commit without a composition raises `PreviewTextInput`/`TextInput` only, where `ImmComposition` raises a start event with the
  result as composition text first.
- The text of a `TextBox` contains the composition text while composing, so a binding with `PropertyChanged` sees it, as in WPF.

The tests use fakes and a scripted display server, not a real compositor with a real input method.

Verified on Linux. Not verified on Windows or macOS.
