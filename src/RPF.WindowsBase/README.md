# RPF.WindowsBase.Canonical

This package is RPF's `WindowsBase` assembly: dependency properties, `Freezable`, the dispatcher and basic geometry types.

## When you need it

`ReactiveUI.RPF.Sdk` adds it to portable `UseWPF` projects. Add it by hand for a project that needs these types without a UI.

## Declare a dependency property

A dependency property is a property that the UI system stores and tracks for you.

```csharp
using System.Windows;

public sealed class Counter : DependencyObject
{
    public static readonly DependencyProperty CountProperty =
        DependencyProperty.Register(nameof(Count), typeof(int), typeof(Counter));

    public int Count
    {
        get => (int)GetValue(CountProperty);
        set => SetValue(CountProperty, value);
    }
}
```

## Documentation

- [Dependency properties](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/fundamentals/dependency-properties.md)
- [Threading](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/fundamentals/threading.md)

## License

MIT license. External libraries keep their own licenses.
