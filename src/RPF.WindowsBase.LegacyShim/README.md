# RPF.WindowsBase

This package keeps the old unsigned `RPF.WindowsBase.dll` for assemblies compiled against it. It forwards their types to `RPF.WindowsBase.Canonical` and `RPF.PresentationFramework`.

## When you need it

Only for existing binaries or references that name it. `ReactiveUI.RPF.Sdk` projects get it through `RPF.WindowsBase.Facade`.

New projects use `RPF.WindowsBase.Canonical`.

## Limits

- Code compiled against the old strong-named `WindowsBase` that uses `CornerRadius`, `Thickness` or `PropertyPath` must be rebuilt.

## Documentation

- [Migrate a WPF app](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/getting-started/migrate-a-wpf-app.md)

## License

MIT license. External libraries keep their own licenses.
