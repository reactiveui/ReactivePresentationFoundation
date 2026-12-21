# Desktop verification on 21 December 2026

The baseline was 36cfe573. Windows x64 comparisons used genuine WPF 11.0.0. The managed runs test RPF on each operating system. The following evidence closes the listed verification items.

## Automation, fonts and printing

* ControlType and FontFamilyMapCollection matched across 556 observations. All 39 identifiers matched in English and 13 shipped translations, including programmatic names, localized names, ordered pattern alternatives, exclusions and required properties. The remaining ten observations checked cached writable anonymous maps, read-only empty Arial maps, 173 Global User Interface maps, retargeting, line spacing and clearing. The comparison read static fields first. Parallel lookup exposed a separate initialization race on Windows and Fedora. Six fresh Windows processes and a Fedora run passed the 63 identifier cases after the fix. Windows coverage reached 27/27 initializer lines and 2/2 branches. See [lookup measurements](../benchmarks/RPF.AutomationIdentifier.Benchmarks/README.md).
* SystemFonts matched for Caption, SmallCaption, Menu, Status, Message and Icon. This Windows profile reported Segoe UI, 12 DIP, normal weight and style without decorations. Other platforms use their own font settings.
* PrintQueueCollection and PrintTicketConverter matched eight observations with Microsoft Print to PDF. Enumeration, lookup and refresh agreed on queue, driver and zero jobs. Printer and user defaults preserved 220 public and 5,208 private bytes through conversion. An unknown queue gave PrintQueueException with HRESULT 0x80070709. Installed queue tests exercise both defaults, orientations and two copies. Windows passed nine local cases. Fedora passed eight and skipped one Windows case. No physical output, remote administration or live AD RMS was verified.

## Controls and documents

Windows STA comparisons and portable tests covered the following contracts.

* GroupItemAutomationPeer reported reset and explicit set metadata, delegated expansion to the template expander and omitted the provider without it. DocumentViewerAutomationPeer exposed the scroll provider after parent layout and had none standalone. UIElementAutomationPeer provided stable synchronized input, rejected zero, enforced an exclusive listener and allowed reuse after cancellation.
* PasswordBox and PasswordBoxAutomationPeer hid the value, exposed password and text semantics, disabled cut and copy and supported selection and deletion. DataGrid preserved an editing cell across other columns moving or hiding and aligned new items with a grouped row. A native probe realized its last column prematurely, so DataGridAutomationPeer remains open.
* BindingOperations and MultiBinding preserved child expressions and source identity, updated formatted text, detached on clear and found an ancestor through VisualBrush content after data binding. BlockUIContainer exposed three symbols with a child and two without, with the corresponding adjacency, insertion and text range differences. RPF tests cover separate boundary stops at stable UTF-16 offsets.
* The platform execution checks for StickyNoteControl, GridViewColumnHeader and DocumentAutomationPeer exercised text and ink notes, header resizing and reorder, and fixed and flow text geometry, ranges and word boundaries. These checks do not establish Native AOT behavior or pixel equivalence.

## Runs and limits

The [candidate matrix](https://github.com/reactiveui/ReactivePresentationFoundation/actions/runs/50882070167) passed on x64 and Arm64 Windows, Linux and macOS with 407 Presentation and 17 font cases per runner without skips. Full matrix selections per architecture passed 2,834 with 135 skips on Windows, 2,936 with 33 skips on Linux and 2,901 with 68 skips on macOS. The [382-case](https://github.com/reactiveui/ReactivePresentationFoundation/actions/runs/50884648648) and [205-case](https://github.com/reactiveui/ReactivePresentationFoundation/actions/runs/50887313027) Release selections passed without skips on Windows, Linux and both Macs. Selections overlap.

Local Windows and Fedora runs passed both Release selections, a 419-case layout and contracts selection and the expanded 434-case selection including [package reads](package-page-read-failure-evidence.md), without skips. The candidate runs preceded the package change. The PR workflow includes that change and combines the extra desktop filters. [Software rendering](blur-shadow-wpf11.md) still differs in 14 scenes.
