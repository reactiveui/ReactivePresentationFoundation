# Explicit-source OneWay bindings on nonvisual owners

Subsequent work also supports `RelativeSource.Self` on mutable `Freezable` targets: the binding reads and observes the target itself, independently of its inheritance context. The inspection gallery demonstrates this with a self-bound image holder. Other contextual selectors on nonvisual targets remain outside this route; the original scope and measurements below describe the earlier explicit-source slice.

`BindingOperations.SetBinding` now supports `BindingMode.OneWay` on ordinary `DependencyObject` and `FrameworkContentElement` targets when `Binding.Source` is non-null and explicit. This extends the existing nonvisual `OneTime` path. A `Run`, for example, can observe a model that implements `INotifyPropertyChanged`:

```csharp
using System.Windows.Data;
using System.Windows.Documents;

var run = new Run();
BindingOperations.SetBinding(run, Run.TextProperty,
    new Binding("Name") { Source = model, Mode = BindingMode.OneWay });
```

Matching property notifications refresh the target on its dispatcher thread. A null or empty notification name refreshes the path; unrelated names are ignored. Replacing an intermediate path object retires its old suffix subscriptions. Real dependency-property sources use their existing change stream. An already frozen `Freezable` source is read without registering a mutable dependency-property subscription.

The local value remains the actual `BindingExpression`. `SetCurrentValue` preserves it until a later source publication; clearing, scalar replacement, or another binding retires its subscriptions. The source, path, and mode are captured before admission callbacks. Existing mutable binding-definition behavior remains an RPF policy; this feature does not add WPF definition sealing.

Foreign notifications enqueue a callback that contains only a weak reference to the source relay. Reading the path, publishing, and removing listeners occur on the target's owner thread. Stale queued work cannot revive a cleared or replaced binding. Dead listeners may be pruned by later owner-thread delivery; collection alone does not promise immediate event unsubscription. Dispatcher shutdown can leave an inert listener rather than invoke an arbitrary remove accessor on a foreign producer thread.

Reentrant getter, converter, and registration notifications use the existing 32-pass transfer limit. An unsuccessful initial binding removes its still-owned pending origin without restoring a retired predecessor. Later transfer failures preserve the installed expression and its last accepted base. Cleanup claims are released before application remove callbacks; a reentrant replacement keeps authority and the first original error remains observable.

Nonvisual `Default`, `TwoWay`, `OneWayToSource`, contextual selectors (`ElementName`/`RelativeSource`), null explicit sources, and `Freezable`/`Animatable` targets remain outside this slice. Existing FrameworkElement binding behavior is retained. This is bounded portable behavior; native Windows/macOS WPF scheduling, pruning, and exceptional-edge equivalence have not been established.

The validation packet records the unchanged genuine/SDK caller, physical producer and live idle-owner tests, frozen-source cleanup, exact private runtime owners, and the current full regression counts. The original eight-mode allocation actor reports 120 B ordinary construction, 160 B content construction, 0 B warm reads/local reads, 96 B scalar write/clear, 104 B current writes, and 4820.140625 B for its existing FE binding construction control; all match its before results. The positive allocation control is 4120 B with 512 escaped samples. These are the fixed actor's operations on .NET 10.0.12, not a measurement of general OneWay subscription costs or native WPF speed. One observer Boolean is added; no object-padding or universal zero-cost claim is inferred.

[Validation evidence](validation/nonvisual-oneway/README.md) records the final 2,599 passing tests (551 WindowsBase, 1,873 PF, 175 Skia), including all 36 new operational rows. One obsolete rejection argument was replaced, so the net increase is 35 rows. Normal product/test builds and the current actual-SDK caller build completed with zero warnings and errors.
