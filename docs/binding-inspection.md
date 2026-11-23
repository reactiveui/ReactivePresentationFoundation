# Inspecting installed bindings

`BindingOperations.GetBinding(target, dp)` returns the authored `Binding` retained by an installed expression, or `null` when none is installed. `BindingOperations.IsDataBound(target, dp)` reports whether that property retains an installed binding definition. Both reject a null `target` or `dp` with `ArgumentNullException` and use the existing expression query route and target dispatcher checks.

```csharp
Binding? definition = BindingOperations.GetBinding(target, valueProperty);
bool installed = BindingOperations.IsDataBound(target, valueProperty);
```

For supported `OneTime` and `OneWay` bindings, the returned definition keeps its authored identity. `SetCurrentValue` preserves it; replacement exposes the new definition; `ClearBinding`, `ClearValue`, and an ordinary replacement value remove it. A different property and an unbound local value report no binding. This query addition does not expand supported binding modes or aggregate binding support, or complete the WPF `BindingOperations` API.

Compiled `{TemplateBinding}` retains an explicit synthetic-origin marker. Public binding queries exclude those expressions while value transfer remains active. Ordinary authored bindings, including `{Binding ..., RelativeSource={RelativeSource TemplatedParent}}` and existing two-argument `SetTemplateBinding` calls, remain visible. The new three-argument `SetTemplateBinding` overloads are RPF compiler helpers, not WPF API matches. Previously compiled XAML must be rebuilt to emit the marker.

Four portable tests passed against actual product compiler output using supported `Button` template targets. They cover origin-sensitive queries, live source changes, local precedence and restoration, helper routes, ordinary bindings, style observers, and compiler emission/errors. Clearing is exercised after replacing the template expression with an ordinary binding; clearing an active synthetic expression remains unverified. Changed executable coverage was 11/11 lines and 4/4 branches (100% each), with a separate PDB proof accounting for 12 visible sequence points, including both marker accessors. These are portable RPF results, not native Windows runtime evidence. See the [origin fixture](../validation/TemplateBindingOriginV720/README.md) and [validation dossier](validation/template-binding-origin-2026-10-17/README.md).

Five portable caller tests cover ordinary, visual and content targets, identity, replacement, clearing, current values, null arguments and physical foreign-thread access. The same caller compiles against official Microsoft WPF 10.0.13 references. Selected public names, flags and parameter shapes match; metadata separately records the existing `WindowsBase` versus `RPF.WindowsBase` type-owner split. Native WPF execution, exception ordering and complete native exception behavior remain unverified. See the [fixture](../validation/BindingInspectionParityV682/README.md) and [frozen evidence](validation/binding-inspection-2026-10-17/README.md).

## MultiBinding in a BindingGroup

A `MultiBinding` whose `BindingGroupName` is set no longer throws. The expression joins the group with that name that is found on the target or one of its ancestors, as a `Binding` with a group name does, appears in `BindingGroup.BindingExpressions` and leaves the group when the binding is cleared. A name that matches no ancestor group, and the default empty name, leave the expression ungrouped. A `MultiBinding` used as a trigger condition ignores the name.

While the expression is in a group and its `UpdateSourceTrigger` is `Default`, an edit of the target only marks the expression dirty, so `BindingGroup.IsDirty` is true. `CommitEdit` and `UpdateSources` run the reverse converter once for the pending edit and write every child source that accepts a value; `CancelEdit` restores the target from the sources. The source objects the children write to take part in the group's `IEditableObject` transactions. An explicit `UpdateSourceTrigger` other than `Default` keeps its own behaviour, as for a `Binding`.

Not implemented: a group's validation rules cannot read the proposals of the children through `BindingGroup.GetValue`, `SharesProposedValues` does not retain them, and a `MultiBinding` without a name does not join the implicit group of its data context (WPF decides that per child binding).

Verified on Linux. Not verified on Windows or macOS.

## Binding.AsyncState

`Binding.IsAsync` reads the source on a worker thread and shows the fallback value meanwhile; this already works. In WPF 11.0.0 `Binding.AsyncState` is only copied into the asynchronous request objects (`AsyncGetValueRequest` and `AsyncSetValueRequest`, as their binding state) and nothing reads it, so RPF stores it and does not pass it on.

Verified on Linux. Not verified on Windows or macOS.
