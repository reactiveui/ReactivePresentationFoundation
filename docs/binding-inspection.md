# Inspecting installed bindings

`BindingOperations.GetBinding(target, dp)` returns the authored `Binding` retained by an installed expression, or `null` when none is installed. `BindingOperations.IsDataBound(target, dp)` reports whether that property retains an installed binding definition. Both reject a null `target` or `dp` with `ArgumentNullException` and use the existing expression query route and target dispatcher checks.

```csharp
Binding? definition = BindingOperations.GetBinding(target, valueProperty);
bool installed = BindingOperations.IsDataBound(target, valueProperty);
```

For supported `OneTime` and `OneWay` bindings, the returned definition keeps its authored identity. `SetCurrentValue` preserves it; replacement exposes the new definition; `ClearBinding`, `ClearValue`, and an ordinary replacement value remove it. A different property and an unbound local value report no binding. This query addition does not expand supported binding modes or aggregate binding support, or complete the WPF `BindingOperations` API.

Compiled `{TemplateBinding}` retains an explicit synthetic-origin marker. Public binding queries exclude those expressions while value transfer remains active. Ordinary authored bindings, including `{Binding ..., RelativeSource={RelativeSource TemplatedParent}}` and existing two-argument `SetTemplateBinding` calls, remain visible. The new three-argument `SetTemplateBinding` overloads are RPF compiler helpers, not WPF API matches. Previously compiled XAML must be rebuilt to emit the marker.

Four portable tests passed against actual product compiler output using supported `Button` template targets. They cover origin-sensitive queries, live source changes, local precedence and restoration, helper routes, ordinary bindings, style observers, and compiler emission/errors. Clearing is exercised after replacing the template expression with an ordinary binding; clearing an active synthetic expression remains unverified. Changed executable coverage was 11/11 lines and 4/4 branches (100% each), with a separate PDB proof accounting for 12 visible sequence points, including both marker accessors. These are portable RPF results, not native Windows runtime evidence. See the [origin fixture](../validation/COHORTS.md) and [validation dossier](validation/template-binding-origin-2026-10-17/README.md).

Five portable caller tests cover ordinary, visual and content targets, identity, replacement, clearing, current values, null arguments and physical foreign-thread access. The same caller compiles against official Microsoft WPF 10.0.13 references. Selected public names, flags and parameter shapes match; metadata separately records the existing `WindowsBase` versus `RPF.WindowsBase` type-owner split. Native WPF execution, exception ordering and complete native exception behavior remain unverified. See the [fixture](../validation/COHORTS.md) and [frozen evidence](validation/binding-inspection-2026-10-17/README.md).

## Bindings on targets that are not elements

A `Freezable`, `CollectionViewSource`, `InputBinding` or `FrameworkContentElement` that is bound through `BindingOperations.SetBinding` resolves its source through its mentor, the nearest `FrameworkElement` or `FrameworkContentElement` reached through the inheritance-context chain (`Helper.FindMentor` in WPF). The mentor is found once per target and cached; only a change of the inheritance context of the target (`InheritanceContextChanged`, which also reaches a target that sits deeper in a chain of freezables) invalidates the cache and makes the binding resolve again, so a re-evaluation allocates nothing for the lookup.

- `DataContext` is the `DataContext` of the mentor, followed live. Without a mentor the binding stays inactive (the target keeps its default) and starts as soon as a mentor exists, with no trace output.
- `ElementName` is looked up in the name scope that holds the mentor, with the same scope rules as for an element (template scopes, popups, content roots). A `FrameworkContentElement` mentor looks through its logical parents to the nearest `FrameworkElement`.
- `RelativeSource` `Self` is the target itself and needs no mentor. `FindAncestor` needs no mentor either: from a target that is not an element it starts at the inheritance context of the target and follows the inheritance-context chain, a step at a time, through the host element and on through its visual and logical parents, as WPF does (`RelativeObjectRef` through `FrameworkObject.GetPreferVisualParent`). It includes the host element and counts levels from the target. `TemplatedParent` is the templated parent of the mentor, and `PreviousData` starts at the mentor, which must be a generated container; both stay on the mentor.
- `MultiBinding` is accepted on such targets with the same child sources and the same deferral. Its children use the same observer as a single `Binding`. `UpdateSourceTrigger=LostFocus` never fires on them because they have no focus.
- A `Binding` with an explicit `Source` needs no mentor.
- `PriorityBinding` is accepted on such targets. Its children are real single-source expressions that resolve through the mentor of the target; they activate in priority order, a child that has no mentor or no value yet is skipped, and the active child switches when a higher child becomes available, as for an element. Edits of the target are observed only when a child writes its source. The parent expression is stored as a raw local value of the target.
- `TwoWay` and `OneWayToSource` are accepted on a plain `DependencyObject`; the default mode follows `FrameworkPropertyMetadata.BindsTwoWayByDefault` of the property, as in WPF.
- A `Visual3D` takes its inheritance context from its parent visual (a `Viewport3D` element for the children of its viewport), so `DataContext`, `ElementName` and `RelativeSource` bindings on its properties, and on its `Model3D`, `Material` and `Transform3D` sub-objects, resolve and follow changes.

Still open: the columns of data grids have no inheritance-context chain in RPF, so their bindings stay inactive. A `FindAncestor` search that starts at an element does not fall back to the inheritance context of an element without a parent, as WPF does.

The `NotSupportedException` that `MultiBinding.Bindings`, `PriorityBinding.Bindings` and the condition of a trigger throw for a child that is not a `Binding` is the WPF contract (`BindingCollection` accepts `Binding` only) and stays. `BindingConverterContext.BaseUri` is read-only for the same reason, and the `CompositeCollection` view and the cross-thread collection view refuse changes as in WPF.

Verified on Linux. Not verified on Windows or macOS.

## MultiBinding in a BindingGroup

A `MultiBinding` whose `BindingGroupName` is set no longer throws. The expression joins the group with that name that is found on the target or one of its ancestors, as a `Binding` with a group name does, appears in `BindingGroup.BindingExpressions` and leaves the group when the binding is cleared. A name that matches no ancestor group, and the default empty name, leave the expression ungrouped. A `MultiBinding` used as a trigger condition ignores the name.

While the expression is in a group and its `UpdateSourceTrigger` is `Default`, an edit of the target only marks the expression dirty, so `BindingGroup.IsDirty` is true. `CommitEdit` and `UpdateSources` run the reverse converter once for the pending edit and write every child source that accepts a value; `CancelEdit` restores the target from the sources. The source objects the children write to take part in the group's `IEditableObject` transactions. An explicit `UpdateSourceTrigger` other than `Default` keeps its own behaviour, as for a `Binding`.

The children of the multi-binding take part in the proposed values of the group, as they do in WPF 11.0.0. While a group validates, `BindingGroup.GetValue` and `TryGetValue` return, for the source item and property that a writable child resolves, the value that the reverse converter produced for that child at the `RawProposedValue` step, and the value after the child's own converter and default conversion at the later steps. Outside a validation pass they return the value of the target, as WPF does for a child of a multi-binding. When `SharesProposedValues` is true, the proposals of a dirty multi-binding stay in the group after the expression leaves it, and they are discarded when a successful commit consumes them or when a multi-binding joins the group again for the same source item. A converter that cannot split the edit (it returns `null` or an unavailable value) drops the edit without a proposal, as before.

A `MultiBinding` with the default empty `BindingGroupName` joins the implicit group of the nearest `BindingGroup` of its target as WPF decides it, child by child in order: the first child that writes its source and resolves it through the data context (no `Source`, `ElementName` or `RelativeSource`) decides, and the data context of the target must equal that of the group's owner. A child writes its source when its mode is `TwoWay` or `OneWayToSource`, and a child whose mode is `Default` follows the metadata of the target property, not the mode of the multi-binding. A one-way multi-binding does not join. A multi-binding on `DataContext` or on `ContentPresenter.Content` uses the parent element as the context. A `PreviousData` child decides with the container before the target: its context element is that previous sibling, the multi-binding joins the group of that element when the data context of the element equals that of the group owner, and stays ungrouped otherwise; a `PreviousData` child that has no previous sibling does not decide and the next child does. While the previous sibling is not known yet (the child attaches after the layout), the multi-binding stays ungrouped and decides again when the child reports its first value. A `null` name never joins a group.

The validation rules of the `MultiBinding` run at the upstream steps. `RawProposedValue` receives the value of the target, `ConvertedProposedValue`, `UpdatedValue` and `CommittedValue` receive the array of the child values after their own conversion. In a group the rules of the multi-binding run when the group reaches the step, between the group's own rules for the step; outside a group they run in order during `UpdateSource`. A failing rule publishes its `ValidationError` on the target and stops the write. `ValidatesOnTargetUpdated` rules and the `ValidatesOnExceptions` and `ValidatesOnDataErrors` conveniences of `MultiBinding` are not evaluated, as in WPF. An explicit `DataErrorValidationRule` in the rules of the multi-binding throws `InvalidOperationException` from the update, as in WPF; an explicit `NotifyDataErrorValidationRule` accepts every value. Rules in the `ValidationRules` of a child act on that child.

A child observes `INotifyDataErrorInfo` on its source item and on its value when both the child and the multi-binding keep `ValidatesOnNotifyDataErrors` (the default) and the child reads its source (not `OneTime`, mode `OneWay` or `TwoWay`). The errors appear on the target with the child expression as `BindingInError` and clear when the source clears them. A notification from another thread is applied on the dispatcher of the target. Clearing the binding releases the subscriptions. RPF deviation: the `RuleInError` of an error from an explicit `DataErrorValidationRule` of a child is `DataErrorValidationRule.Instance`, not the rule of the binding.

Failures of the children and of the converter are reported through `BindingDiagnostics.BindingFailed` with the codes of WPF: 40 and 4 for an unresolved path or source of a child, 6, 7 and 8 for the converter and setter of a child, 5 for a value the target rejects, and 27, 30 and 32 when the reverse conversion of the multi-binding returns null, the wrong number of values or an unavailable value. The text after the code follows WPF for the child codes; the text ends with the description of the expression that WPF's `TraceData` writes: `BindingExpression:Path=...; DataItem=...; target element is ...; target property is ...` for a child, and the target element and property for the multi-binding expression. A single binding does not report code 5 yet.

Verified on Linux. Not verified on Windows or macOS.

## Binding.AsyncState

`Binding.IsAsync` reads the source on a worker thread and shows the fallback value meanwhile; this already works. In WPF 11.0.0 `Binding.AsyncState` is only copied into the asynchronous request objects (`AsyncGetValueRequest` and `AsyncSetValueRequest`, as their binding state) and nothing reads it, so RPF stores it and does not pass it on.

A `DataGridColumn` has no inheritance context, as in WPF: it derives from `DependencyObject` and the grid provides none. A binding on a column that needs the data context of the grid therefore stays inactive; give it a `Source`, or reach the data context through a `Freezable` resource.

Verified on Linux. Not verified on Windows or macOS.

## MultiBinding status and sentinels

A `MultiBindingExpression` reports a `Status` as WPF does. It is `Unattached` until its children attach and `Active` afterwards. `UpdateTargetError` is set, and stays set, when the result is unavailable and the multi-binding has no `FallbackValue`. `UpdateSourceError` is set when the reverse conversion or a child setter fails, and is reset at the start of the next update of the sources. A child reports `PathError` when its path does not resolve.

A child converter that returns `Binding.DoNothing` keeps the previous value of that child. On the first transfer the child offers its fallback value, or `DependencyProperty.UnsetValue` when it has none.

A multi-binding without a converter applies its `StringFormat` to a string target only. For any other target nothing is transferred, trace code 28 is reported and the target reads the fallback value or its default.

A child converter runs when the source of that child changes or the child refreshes, not when another child changes, because the child keeps its converted value, as `BindingExpression` does. An explicit `DataErrorValidationRule` in the rules of a child runs as a rule of that child, so `ValidationError.RuleInError` is that instance and `BindingInError` the child expression.

The children are `BindingExpression` instances, as in WPF, so an element of `MultiBindingExpression.BindingExpressions` can be cast to `BindingExpression`. Each child is created in a multi-binding child mode that RPF adds to `BindingExpression`: the expression keeps its own `ParentBindingBase`, `DataItem`, `ResolvedSource` and `ResolvedSourcePropertyName`, and hands the transfer, the update, the validation, the data-error notifications and the disposal to the internal `MultiBindingExpression.MultiBindingChild` role of its multi-binding. `BindingExpressionBase.RootBindingExpression` of a child is the `MultiBindingExpression`, and `UpdateTarget` on a child refreshes the multi-binding.

Verified on Linux. Not verified on Windows or macOS.

## FindAncestor through an inheritance context

A `RelativeSource` with `Mode=FindAncestor` continues from the last visual or logical parent to the inheritance context, as `FrameworkObject.GetPreferVisualParent` does. An element in the content of a `VisualBrush` or `BitmapCacheBrush` therefore finds the ancestors of the element that owns the brush, and the binding re-resolves when the inheritance context changes.

Verified on Linux. Not verified on Windows or macOS.
