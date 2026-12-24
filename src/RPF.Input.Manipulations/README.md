# RPF.Input.Manipulations

This package is the `System.Windows.Input.Manipulations` assembly. It turns moving touch points into translation, scale and rotation, and adds inertia.

## When you need it

`ReactiveUI.RPF.Sdk` adds it to portable `UseWPF` projects. Add it by hand to use it without a UI. It has no other RPF dependency.

## Process touch points

```csharp
using System.Windows.Input.Manipulations;

var processor = new ManipulationProcessor2D(Manipulations2D.All);
processor.Delta += (_, e) => Console.WriteLine(e.Delta.TranslationX);

processor.ProcessManipulators(0, [new Manipulator2D(1, 10, 10)]);
processor.ProcessManipulators(100_000, [new Manipulator2D(1, 30, 10)]);
processor.CompleteManipulation(200_000);
```

Timestamps are in 100 nanosecond units. You supply the input and the timing.

## Documentation

- [Input](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/fundamentals/input.md)

## License

MIT license. External libraries keep their own licenses.
Parts adapt source from [dotnet/wpf](https://github.com/dotnet/wpf) (MIT, .NET Foundation and Contributors).
The package holds the notices in `licenses/NOTICE.txt` and `licenses/DOTNET-WPF-LICENSE.txt`.
