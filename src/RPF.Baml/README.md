# RPF.Baml

This package loads BAML, the binary form of XAML inside an assembly that Microsoft's WPF tools compiled.

## When you need it

`ReactiveUI.RPF.Sdk` adds it to portable executable projects. Your own XAML is compiled to C# and does not use it.

## Limits

- It reads a subset of the BAML format. Check each precompiled control and resource dictionary that you use.
- It finds types and members by name at run time. A trimmed or Native AOT app must keep them.

## Documentation

- [Migrate a WPF app](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/getting-started/migrate-a-wpf-app.md)
- [XAML](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/fundamentals/xaml.md)

## License

MIT license. External libraries keep their own licenses.
The list of known BAML type and property names comes from [dotnet/wpf](https://github.com/dotnet/wpf) (MIT, .NET Foundation and Contributors).
The package holds the notices in `licenses/NOTICE.txt` and `licenses/DOTNET-WPF-LICENSE.txt`.
