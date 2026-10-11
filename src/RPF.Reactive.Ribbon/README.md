# RPF.Reactive.Ribbon

Typed observables of the properties and events of the WPF ribbon (`System.Windows.Controls.Ribbon`), for portable RPF and native Microsoft WPF.

Each dependency property `X` of a ribbon type gives `ObserveX()`, which emits the current value and then each change, and each event `E` gives `ObserveE()`, which emits the event arguments. Attached properties and events are static members of their owner. The members are generated at build time on ReactiveUI.Primitives without reflection, so they are safe for trimming and Native AOT, and they sit in the namespace of the observed type:

```csharp
using System.Windows.Controls.Ribbon;

IObservable<bool> onTop = ribbon.ObserveShowQuickAccessToolBarOnTop();
```

See [reactive programming](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/consumer/reactive-programming.md) for the conventions shared with `RPF.Reactive`.
