# RPF.Core

This package holds reactive property storage and the run-time parts of compiled bindings. RPF's dependency properties are built on it.

## When you need it

You do not add it yourself. It comes with the RPF UI packages. Add it by hand only to use the store without any UI.

## Store a value and watch it

```csharp
using ReactiveUI.Primitives;
using RPF.Core;

var title = new ReactiveProperty<string>("Title", "Untitled");
var store = new ReactivePropertyStore();

using var subscription = store.ObserveValue(title).Subscribe(static value => Console.WriteLine(value));
store.SetValue(title, "Notes");
```

## Limits

- The store is not a dispatcher and has no visual tree. It is not a replacement for `DependencyObject`.

## Documentation

- [Reactive property store](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/reactive/reactive-property-store.md)
- [Compiled bindings](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/data/compiled-bindings.md)

## License

MIT license. External libraries keep their own licenses.
