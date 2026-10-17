# Inspecting installed bindings

`BindingOperations.GetBinding(target, dp)` returns the authored `Binding` retained by an installed expression, or `null` when none is installed. `BindingOperations.IsDataBound(target, dp)` reports whether that property retains an installed binding definition. Both reject a null `target` or `dp` with `ArgumentNullException` and use the existing expression query route and target dispatcher checks.

```csharp
Binding? definition = BindingOperations.GetBinding(target, valueProperty);
bool installed = BindingOperations.IsDataBound(target, valueProperty);
```

For supported `OneTime` and `OneWay` bindings, the returned definition keeps its authored identity. `SetCurrentValue` preserves it; replacement exposes the new definition; `ClearBinding`, `ClearValue`, and an ordinary replacement value remove it. A different property and an unbound local value report no binding. This query addition does not expand supported binding modes or aggregate binding support, or complete the WPF `BindingOperations` API.

Compiled `{TemplateBinding}` currently lowers to a synthetic `Binding`, which these queries can expose as a bound definition. The verified identity claims cover ordinary authored bindings; template markup provenance requires a separate repair.

Five portable caller tests cover ordinary, visual and content targets, identity, replacement, clearing, current values, null arguments and physical foreign-thread access. The same caller compiles against official Microsoft WPF 10.0.13 references. Selected public names, flags and parameter shapes match; metadata separately records the existing `WindowsBase` versus `RPF.WindowsBase` type-owner split. Native WPF execution, exception ordering and complete native exception behavior remain unverified. See the [fixture](../validation/BindingInspectionParityV682/README.md) and [frozen evidence](validation/binding-inspection-2026-10-17/README.md).
