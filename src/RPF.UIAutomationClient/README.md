# RPF.UIAutomationClient

This package lets code read and operate a UI through UI Automation, the tree that describes controls to other programs.

## When you need it

`ReactiveUI.RPF.Sdk` adds it to portable `UseWPF` projects. It is useful for tests.

## Find a button and click it

```csharp
using System.Windows.Automation;

var condition = new PropertyCondition(AutomationElement.NameProperty, "Delete note");
var found = AutomationElement.RootElement.FindFirst(TreeScope.Descendants, condition);
if (found is not null && found.TryGetCurrentPattern(InvokePattern.Pattern, out var pattern))
{
    ((InvokePattern)pattern).Invoke();
}
```

## Limits

- On the portable backend it sees only the windows of your own process.

## Documentation

- [Accessibility](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/platform/accessibility.md)

## License

MIT license. External libraries keep their own licenses.
Parts adapt source from [dotnet/wpf](https://github.com/dotnet/wpf) (MIT, .NET Foundation and Contributors).
The package holds the notices in `licenses/NOTICE.txt` and `licenses/DOTNET-WPF-LICENSE.txt`.
