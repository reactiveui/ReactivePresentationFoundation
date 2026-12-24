# RPF.Reactive.Themes.Classic

This package adds typed observables for the properties of the Classic theme types in `Microsoft.Windows.Themes`. An observable is a stream of values you can subscribe to.

## When you need it

Add it by hand when you style with the Classic theme types. The SDK does not include it.

```xml
<PackageReference Include="RPF.Reactive.Themes.Classic" Version="VERSION" />
```

`VERSION` is your RPF package version.

## Watch a theme property

```csharp
using Microsoft.Windows.Themes;

IObservable<ClassicBorderStyle> values = decorator.ObserveBorderStyle();
```

## Limits

- The theme assemblies declare the same type names. Add only the package that matches the theme you use.

## Documentation

- [Reactive packages](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/reactive/packages.md)
- [Themes](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/fundamentals/themes.md)

## License

MIT license. External libraries keep their own licenses.
