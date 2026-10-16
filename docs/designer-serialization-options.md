# Designer serialization options

`System.Windows.Markup.DesignerSerializationOptions` is a flags enum that currently exposes one option: `SerializeAsAttribute` (`1`). It selects attribute-form serialization for a member. Although the enum has `[Flags]`, its supported value set contains only this single flag.

`DesignerSerializationOptionsAttribute` applies the option to methods, properties, and fields. It is sealed, allows one instance per target, and exposes the selected value through its read-only `DesignerSerializationOptions` property.

The attribute constructor accepts only `SerializeAsAttribute`. Zero, negative values, undefined values, and combinations are rejected with `InvalidEnumArgumentException`; the exception's `ParamName` is `null`. This matches the canonical WindowsBase behavior despite the `[Flags]` annotation.

The types describe an option for designer serialization. Their presence does not imply that the RPF designer or XAML serialization pipeline consumes the attribute or implements designer serialization.

Parity evidence and its scope are documented in [the validation README](../validation/DesignerSerializationOptionsParity/README.md).
