# XAML markup-extension receivers

`XamlObjectWriter` offers a completed `MarkupExtension` to its destination type's `SetMarkupExtensionHandler` before evaluating the extension. Ordinary members use the actual parent `XamlType`; attachable members use their declaring type. Unknown members, missing declaring types and absent handlers fall back to normal evaluation.

The callback receives the destination member, extension, target object and the same service provider later passed to `ProvideValue`. Its current type supports inherited receiver dispatch and explicit `CallBase`. If the callback sets `Handled`, the writer skips both `ProvideValue` and its own destination assignment: the receiver owns that assignment. Otherwise, the writer evaluates and assigns the supplied value through its existing completion path.

Receiver exceptions propagate directly. Exceptions from `ProvideValue` retain the writer's `XamlObjectWriterException` wrapping and line information. A root extension has no destination receiver; `SkipProvideValueOnRoot` still controls root evaluation. Forward name references, delayed extension reevaluation and root self-reference completion retain their existing fixup paths.

The focused consumer covers handled and unhandled dispatch, inheritance/CallBase, attached receivers, missing handlers, legitimate custom-schema descriptors with unavailable declaring types, exception boundaries, root evaluation, writer reuse/reentry and direct/indirect/root name fixups. The validation record retains the 13 passing tests, reference-compiled caller, source provenance and 100% selected-method line/branch coverage. This receiver prerequisite does not establish Setter, DataTrigger, style or template activation parity, or execution against the genuine Windows WPF runtime.
