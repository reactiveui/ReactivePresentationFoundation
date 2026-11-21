# XAML attribute type-name registration checks

This fixture links the production registry and disables its reflection fallback at publish time. It checks exact names and assembly contexts, explicit misses, duplicate and conflicting registrations, and empty names under strict Native AOT. The separate `XamlAttributeTypeNameManaged` fixture checks real XAML type and member metadata with both the default and registered configurations.

On Fedora 45, the strict Linux Native AOT executable and both managed configurations passed. These fixtures cover only the exercised lookups; they do not establish Native AOT support for the XAML writer or file dialogs. Windows execution remains unverified.
