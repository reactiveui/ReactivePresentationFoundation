# DataTrigger declarations and binding conditions

Source pin: dotnet/wpf `4726a1a94599e1c2aa090f5326e2ca930f016c7d`,
PresentationFramework/System/Windows/DataTrigger.cs and StyleHelper.cs
TriggerCondition.ConvertAndMatch. Public metadata was inspected from Windows
Desktop reference assemblies 10.0.13; the inspection accompanies the receipts.

DataTrigger now declares the BindingBase-valued Binding property, canonical
UnsetValue comparison default, Setters content property, localization and
dependency metadata, IAddChild and markup-extension receiver. Comparison values
reject expressions and all markup extensions. Receiver fallback calls CallBase.
Setters seal before the comparison value freezes; callbacks can update the
binding/value before the effective condition snapshot is captured. A captured
null remains distinct from an unsealed live template declaration.

Single DataTrigger composite bindings reuse the retained actual-source observers
introduced for Condition69. Tests cover context replacement, aggregate fallback,
target-null and DoNothing, independent cleanup, original exception retention,
late callbacks and reentrant source/style replacement. String comparisons use
the observed type converter with English invariant culture and retain the
original literal after noncritical conversion failure. An evaluator cache tracks
the last non-string type and literal; null/string observations do not clear it.
Unlike WPF's shared compiled-condition cache, this cache belongs to each evaluator.

The compiler accepts one DataTrigger.Binding property element containing Binding
or MultiBinding and preserves resource converter lookup and named setter targets.
Duplicate assignments, invalid namespaces, attributes, text and object counts
receive diagnostics. Generated comparison literals remain strings for runtime
conversion. Two genuine generated consumers execute both binding forms through
context replacement and style retirement on Linux.

Eleven existing callers now construct explicit Binding instances because the
canonical BindingBase property is abstract. No tested caller behavior changed.

This section does not complete TriggerBase inheritance, dispatcher access or
actions, PriorityBinding, data-template trigger execution, shared conversion cache
ownership, single-Binding transfer-policy gaps, Condition.Binding object syntax,
DataTrigger.Value markup/property syntax, BAML or prebuilt WPF binary support.
The compiler's rejection of empty multi-condition collections at this section's
snapshot is addressed by [section 76](../EmptyTriggerConditionsParityV76/README.md).
Full WPF parity remains incomplete.

See [local validation receipts](../../docs/compatibility-receipts/datatrigger71/README.md).
