# RPF.UIAutomationTypes

This package holds the shared UI Automation types: control types, property and pattern identifiers, event data and exceptions.

## When you need it

`ReactiveUI.RPF.Sdk` adds it to portable `UseWPF` projects. The client and provider packages build on it.

```csharp
using System.Windows.Automation;

ControlType type = ControlType.Button;
```

## Documentation

- [Accessibility](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/platform/accessibility.md)

## License

MIT license. External libraries keep their own licenses.
Parts adapt source from [dotnet/wpf](https://github.com/dotnet/wpf) (MIT, .NET Foundation and Contributors).
The package holds the notices in `licenses/NOTICE.txt` and `licenses/DOTNET-WPF-LICENSE.txt`.
