# RPF.Reactive.Ribbon

This package adds typed observables for the properties and events of the WPF ribbon. An observable is a stream of values you can subscribe to.

## When you need it

Add it by hand. The SDK does not include it.

```xml
<PackageReference Include="RPF.Reactive.Ribbon" Version="VERSION" />
```

`VERSION` is your RPF package version. A portable app also needs `RPF.Ribbon`.

## Watch a ribbon

```csharp
using ReactiveUI.Primitives;
using System.Windows.Controls.Ribbon;

using var subscription = ribbon.ObserveIsMinimized()
    .Subscribe(static minimized => Console.WriteLine(minimized));
```

`ObserveX()` gives the current value of property `X`, then each change.

## Documentation

- [Reactive packages](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/reactive/packages.md)
- [Ribbon](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/controls/ribbon.md)

## License

MIT license. External libraries keep their own licenses.
