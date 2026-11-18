# Advanced Selector Composition

The dashboard workspace uses the same WPF source with Microsoft WPF on Windows or Portable RPF on Windows and Linux. The [source-SDK validation project](../../../validation/SelectorCompositionSample/README.md) selects the backend without changing application logic.

`SelectorWorkspace` composes `ListSelectionView`, `ComboSelectionView` and `TabSelectionView`. Each inherits a workspace-local view model. The three selectors share an observable collection of plain data objects and two-way `SelectedItem`; separate two-way `SelectedIndex` and `SelectedValue` projections demonstrate reverse selection and source updates without sharing visual containers. The tab header and selected content use different data templates. Two workspace instances prove that namescopes, bindings, selection and collection changes stay independent.

Each view also owns separate explicit containers. The combo includes nested visual content, a disabled row and a collapsed row. A separate data combo repeats the same object instance twice to test occurrence-preserving selection across insert, move, removal and replacement.

Run with `--full` (or `RPF_SELECTOR_SCENARIO=full`). The scenario checks model-to-control item/value/index changes, control-to-model changes, insert/move/remove/replace/reset, duplicate occurrence, routed keyboard navigation, explicit container eligibility, retained binding-expression identities and instance isolation. It waits for dispatcher idle between operations, allowing normal WPF binding/layout work. Every operation appears in the visible receipt. Pass `--receipt=/path/to/result.txt` or set `RPF_SELECTOR_RECEIPT_PATH` to retain it.

The deterministic keyboard checks raise routed events through the control route. They do not prove physical input delivery. The window exposes a separate physical-key line for manual/native automation. Use the validation instructions to test pointer popups and physical navigation on every backend.

The design follows the shared selected-object composition demonstrated by Microsoft's [DataBindingDemo](https://github.com/microsoft/WPF-Samples/tree/main/Sample%20Applications/DataBindingDemo) and the container/content distinction in [CustomComboBox](https://github.com/microsoft/WPF-Samples/tree/main/Sample%20Applications/CustomComboBox).

## Windows-only boundaries and unclaimed features

Windows HWND hosting, shell/COM integration, and Windows UI Automation provider services are platform integrations. Native WPF popup activation/focus handoff and OS accessibility need Windows evidence; portable selectors still need analogous selection and input behavior. These Windows integrations are excluded from the portable selector contract.

`IsSynchronizedWithCurrentItem=False` deliberately avoids claiming collection-view currency synchronization. Virtualization, editable ComboBox text/IME and full accessibility parity remain separate feature work, not Windows-only selector features.

