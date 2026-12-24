# RPF.System.Xaml

This package is RPF's `System.Xaml` assembly: XAML readers, writers, markup extensions and `XamlServices`.

## When you need it

It comes with the RPF UI packages. Add it by hand to read or write XAML without a UI.

## Save and load an object

```csharp
using System.Xaml;

string xaml = XamlServices.Save(new List<string> { "one", "two" });
object copy = XamlServices.Parse(xaml);
```

## Limits

- These run-time services are separate from the build-time XAML compiler in `ReactiveUI.RPF.Sdk`.
- They use reflection by default. Trimmed and Native AOT apps must keep the types their XAML names.

## Documentation

- [XAML](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/fundamentals/xaml.md)

## License

MIT license. External libraries keep their own licenses.
Third-party notices are inside the package.
