# BindingBase metadata validation

Linux x64, .NET 10 target. All 249 selected cases pass across 17 groups without
failures or skips, including 21 new metadata/serialization cases. PresentationFramework
and presentation-test strict builds report zero warnings and errors. JSON summaries,
individual logs, build receipts and compiled WPF metadata accompany this document.

Coverage includes actual TypeDescriptor serialization, explicit sentinel/null values,
public nullability, binding transfers, groups, validation, triggers and XAML schemas.
The BindingValidationTests group includes its source-lifecycle and notification
partial files. See [canonical evidence and remaining gaps](../../../validation/BindingBaseMetadataParityV81/README.md).
