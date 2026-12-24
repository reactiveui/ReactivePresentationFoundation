# RPF.Native

This package holds small geometry helpers, written in C#. It has no native files.

## When you need it

Most apps do not. Set `RPFIncludeNativeGeometry` to `true` and `ReactiveUI.RPF.Sdk` adds it to a portable executable project.

## Test a point against a rectangle

```csharp
using RPF.Native;

// 1: inside. 0: outside. A negative size or a value that is not finite gives an error code.
int result = NativeGeometry.Contains(0, 0, 100, 50, 10, 10);
```

## Documentation

- [Project options](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/getting-started/project-options.md)

## License

MIT license. External libraries keep their own licenses.
