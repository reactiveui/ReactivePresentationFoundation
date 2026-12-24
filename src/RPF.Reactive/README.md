# RPF.Reactive

This package adds a typed `IObservable<T>` for the dependency properties and events of WPF. A dependency property is a property that the UI system stores and tracks for you. It works with both RPF and Microsoft's WPF.

## When you need it

`ReactiveUI.RPF.Sdk` adds it to `UseWPF` projects. You add nothing.

## Watch properties and events

```csharp
using ReactiveUI.Primitives;
using RPF.Reactive;

using var text = nameBox.ObserveText().Subscribe(static value => Console.WriteLine(value));
using var click = saveButton.ObserveClick().Subscribe(static _ => Console.WriteLine("Saved"));
using var width = nameBox.ObserveValue(FrameworkElement.WidthProperty)
    .Subscribe(static value => Console.WriteLine(value));
```

`ObserveText()` gives the current text, then each change. `dispatcher.ToRpfSequencer()` gives a scheduler that runs work on the UI thread.

## Limits

- Your own controls and third-party controls have no generated methods. Use `ObserveValue` for their dependency properties.
- The ribbon and the theme types have their own `RPF.Reactive.*` packages.

## Documentation

- [Reactive guide](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/reactive/README.md)

## License

MIT license. External libraries keep their own licenses.
