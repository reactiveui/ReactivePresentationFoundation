# RPF.Wpf.Compatibility

This package loads an application that was compiled against Microsoft's WPF and runs it on portable RPF.

## When you need it

`ReactiveUI.RPF.Sdk` adds it to portable executable projects. To rebuild an app from source you do not need it.

## Run a compiled app

```csharp
using RPF.Wpf.Compatibility;

int exitCode = await WpfCompatibilityHost.RunAsync("/apps/Legacy/Legacy.dll", "Legacy.Program", "Main");
```

## Limits

- Only the APIs and compiled markup that RPF supports will run.
- It does not work in single-file or Native AOT apps. Trimmed apps must keep what the loaded app uses.
- Windows-only native code in the app does not run elsewhere.

## Documentation

- [Migrate a WPF app](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/getting-started/migrate-a-wpf-app.md)

## License

MIT license. External libraries keep their own licenses.
