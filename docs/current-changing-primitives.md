# Current-changing event primitives

`System.ComponentModel.CurrentChangingEventArgs` and `CurrentChangingEventHandler` provide WPF's cancellation-event primitives. Applications can derive from the open arguments class and use the canonical delegate in their own events. Both types are implemented by RPF.WindowsBase and forwarded through the WindowsBase facade.

```csharp
using System.ComponentModel;

var change = new CurrentChangingEventArgs(isCancelable: true);
CurrentChangingEventHandler handler = (sender, e) => e.Cancel = true;
handler(sender: null, e: change);
Console.WriteLine(change.Cancel); // true
```

The default constructor creates an initially uncanceled, cancelable event. The bool constructor preserves its `isCancelable` argument. Cancelable events accept both true and false writes. Setting Cancel to true on a noncancelable event throws InvalidOperationException before changing state. RPF accepts false on a noncancelable event and keeps it false. That last edge is an explicit portable policy: the public XML does not distinguish the setter values, and native Windows behavior has not been verified.

The delegate retains the canonical oblivious reference annotations and forwards sender/argument identities, including null boundary values, without an extra guard. Ordinary multicast invocation stops at the original handler exception and preserves cancellation already accepted by earlier handlers. Ordinary event subscriptions retain their targets until removed; these primitives add no global event registry or instance cache.

Independent instances have no dispatcher affinity. Local checks exercise two distinct physical threads and a joined cross-thread handoff. This does not promise synchronization for simultaneous writes to the same instance. Lifetime checks use removed-versus-attached subscribers and released-versus-held arguments as positive controls.

On the measured Linux x64 .NET 10 runtime, each constructor allocates 24 bytes. Warm state reads, accepted write pairs and delegate invocation allocate 0 bytes. The same frozen observer preserves the comparable private two-bool control's 24-byte construction and zero-byte read/write costs, along with the existing DependencyObject 120-byte construction and zero-byte read controls. These are local allocation observations, not native WPF execution or a CPU speed claim.

This is a prerequisite for collection views. It does not add ICollectionView, current-item navigation, CollectionViewSource, view events or currency management. [Validation](validation/current-changing-primitives/README.md) records exact product/source epochs and remaining verification limits.
