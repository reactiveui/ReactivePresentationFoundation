# TemplateKeyConverter

`System.Windows.Markup.TemplateKeyConverter` is a sealed `TypeConverter` in `PresentationFramework`. It exposes the canonical four overrides and nullable-oblivious signatures. Its capability probes, `CanConvertFrom` and `CanConvertTo`, always return `false`, including for `string` and `InstanceDescriptor`.

The conversion methods also reject conversion. `ConvertFrom` delegates to the inherited `GetConvertFromException` helper and throws `NotSupportedException`; a null source reports `TemplateKeyConverter cannot convert from (null).` `ConvertTo` delegates to `GetConvertToException` and throws `NotSupportedException` for supported argument shapes. The observed exception for a null `destinationType` is `NullReferenceException` with `Object reference not set to an instance of an object.` This follows the genuine converter's helper behavior and is part of the measured contract.

This converter's contract concerns `TypeConverter` capability and conversion calls. It does not establish XAML serialization or loading behavior. See the [focused parity record](../validation/TemplateKeyConverterParity/README.md) for public metadata, genuine runtime observations, coverage, and retained build evidence.
