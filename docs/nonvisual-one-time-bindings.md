# Explicit OneTime bindings on nonvisual targets

`BindingOperations.SetBinding` supports a nonnull explicit `Source` and `BindingMode.OneTime` on ordinary `DependencyObject` and `FrameworkContentElement` targets, including document `Run` properties. The same WPF caller source can use these bindings without modification.

```csharp
using System.Windows;
using System.Windows.Data;

var target = new DependencyObject();
var valueProperty = DependencyProperty.Register(
    "ExampleValue", typeof(int), typeof(DependencyObject), new PropertyMetadata(0));
var expression = BindingOperations.SetBinding(target, valueProperty,
    new Binding("Value") { Source = new { Value = 7 }, Mode = BindingMode.OneTime });
var value = (int)target.GetValue(valueProperty);
expression.UpdateTarget();
BindingOperations.ClearBinding(target, valueProperty);
```

The local value is the actual `BindingExpression`, visible through `ReadLocalValue`, the local-value enumerator and binding queries. `SetCurrentValue` preserves that expression. `UpdateTarget` explicitly refreshes it; OneTime bindings do not subscribe to source notifications. Clear, replacement and disposal release the expression's ownership. Later reentrant writes win over a stale transfer or cleanup.

The later [nonvisual OneWay delivery](nonvisual-oneway-binding.md) adds automatic explicit-source updates on these targets. Nonvisual `Freezable`/`Animatable` targets, `Default`/`TwoWay`/`OneWayToSource`, a null `Source`, and `ElementName`/`RelativeSource` selection remain rejected before reading the source or retiring an installed binding. FrameworkElement binding behavior continues through its existing route. Context binding, additional modes and Freezable freezing support require separate work. Binding definition sealing and existing declaration/annotation differences are also separate compatibility gaps.

For a new pending binding, RPF retains the cached previous effective value and captures the currently resolved **uncoerced** winner as its provisional base. A `Binding.DoNothing` transfer leaves that pending state installed. Explicit coercion and invalidation still run the ordinary evaluation/coercion pipeline on the provisional or newer current value. This is a tested portable policy; a native WPF oracle has not established every pending/error/reentry edge. Initial failure removes a still-owned pending origin; it never restores a retired binding. An accepted transfer is preserved if a later callback fails, and a later explicit refresh failure preserves the installed owner/base.

All operations retain target dispatcher checks. No new `DependencyObject` fields or warmed `GetValueCore` lookup were added. One base reference and one boolean were added to `BindingExpression`; the measured existing FrameworkElement binding workload increases from 4,812.140625 to 4,820.140625 bytes per operation (**+8 bytes**). The same frozen actor measured unchanged ordinary DO/FCE construction (120/160), warmed reads (0), write/clear (96) and current-value operations (104); its escaped allocation control remains 4,120 bytes. These are managed allocation measurements on .NET 10.0.12 with 128 warmups and 512 retained samples, not native size or CPU equivalence claims.

Validation includes unchanged genuine-reference and actual RPF SDK callers, 41 focused cases, and 2,427 passing current managed tests (432 WindowsBase, 1,822 PresentationFramework, 173 Skia). Tests cover raw expression identity, accepted versus pending failure, forced coercion, callback reentry/ABA, detached/reparented content, physical foreign-thread errors, and held-root/released-frame lifetime controls. Native Windows/macOS behavior and complete WPF binding parity remain pending. Reproduction tools and compact evidence are in [validation/NonvisualOneTimeBindings](../validation/NonvisualOneTimeBindings/README.md).
