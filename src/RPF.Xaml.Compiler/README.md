# RPF.Xaml.Compiler

This is the compiler that turns XAML files into C# when you build a portable RPF project.

## When you need it

`ReactiveUI.RPF.Sdk` includes it and runs it for you. Do not reference this package from your app.

## Limits

- It accepts a subset of XAML. It reports an error with the file and line for markup it does not accept.
- It needs the .NET 10 runtime, whatever your app targets.
- Windows builds with `RPFBackend` set to `WindowsWpf` use Microsoft's XAML compiler instead.

## Documentation

- [XAML](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/fundamentals/xaml.md)
- [Troubleshooting](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/getting-started/troubleshooting.md)

## License

MIT license. External libraries keep their own licenses.
