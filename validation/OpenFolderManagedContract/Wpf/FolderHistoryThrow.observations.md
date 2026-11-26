# Explicit folder client history after a throwing handler

On 26 November 2026, the existing `validation/FolderHistoryOracle` probe was
built against WPF 11.0.0 and run with the .NET 11.0.0 Windows Desktop runtime.
The probe's `explicit-client` mode assigns a fresh client GUID to each process
and shares it between that process's two dialogs. Both runs used the same
AppUserModelID and temporary root, `AddToRecent=false`, and a second dialog
whose `DefaultDirectory` was `FIRST`.

In the success control, the first chooser was navigated to `SECOND` and the
folder was selected. The second chooser initially displayed `SECOND`.

The comparison run used `explicit-client throw-on-accept`. It navigated to and
selected the same `SECOND` folder. The probe proceeds to its second dialog only
if the throwing `FolderOk` callback observed that folder. The second chooser
again initially displayed `SECOND`, despite the handler throwing. Both second
dialogs were cancelled after observation.

The retained screenshots are `C:/Temp/rpf-folder-history-control-observation.png`
and `C:/Temp/rpf-folder-history-throw-observation.png`. The Computer Run UI
Automation element query returned an error; the identified chooser was operated
using target-checked keyboard input and a screenshot-identified Select button.
The first dialog's managed return value and restored name were not captured in
these runs, so this observation establishes only the callback's intended folder
and the second chooser's visible initial location. It is one Windows host and
does not establish behavior for null client IDs, vetoes, cross-process history,
physical input, or other Shell policies.
