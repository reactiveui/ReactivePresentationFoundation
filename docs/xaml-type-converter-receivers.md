# XAML scalar type-converter receivers

`XamlObjectWriter` offers an eligible scalar member conversion to its destination type's `SetTypeConverterHandler` before `CanConvertFrom`, conversion and ordinary assignment. Ordinary members use the actual parent `XamlType`; attached members use their declaring type. Input must be nonnull, must not be a `MarkupExtension`, and must be a string or not directly assignable to the destination. Dispatch also requires an actual converter, a descriptor with a `ConverterType`, and a descriptor other than the built-in string descriptor.

The callback receives the original value, actual converter instance, shared conversion service/context, `CultureInfo.InvariantCulture`, current receiver type and target object. Inherited handlers and explicit `CallBase` use the existing event arguments. Setting `Handled` skips `ConvertFrom`, ordinary assignment and `XamlSetValueHandler`: the receiver owns assignment. Unhandled input follows conversion and normal assignment; a custom string-to-object conversion runs even when the string is assignable to object. Existing `IgnoreCanConvert` behavior remains.

Receiver exceptions propagate directly. Conversion exceptions retain the writer's existing wrapping and line information. Missing handlers or unavailable attached declaring types fall back to conversion and assignment. Unknown members are rejected before receiver dispatch.

This is a bounded scalar prerequisite. Initialization and every directive, including dictionary keys, bypass receiver dispatch. Canonical dictionary receiver handling requires key conversion policy and retry state absent from the current writer; this change does not establish that parity. Markup-extension/fixup behavior and Setter, style, trigger or general WPF activation parity are outside this claim.

The [validation record](validation/xaml-type-converter-receivers-2026-10-17/README.md) retains 17 passing focused tests, a successful official-reference-compiled caller against the candidate closure, canonical source/license evidence, and 100% selected-source line/branch coverage. It does not represent execution against the genuine Windows WPF runtime.
