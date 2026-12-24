# RPF.UIAutomationProvider

This package holds the interfaces a control implements to describe itself to UI Automation, such as `IValueProvider` and `IRangeValueProvider`.

## When you need it

`ReactiveUI.RPF.Sdk` adds it to portable `UseWPF` projects. You use it when a custom control's automation peer supports a pattern. An automation peer is the object that describes one control.

## Name the pattern your peer supports

```csharp
using System.Windows.Automation.Provider;
using System.Windows.Automation.Peers;
using System.Windows.Controls;

public sealed class NameBoxPeer(TextBox owner) : FrameworkElementAutomationPeer(owner), IValueProvider
{
    public bool IsReadOnly => owner.IsReadOnly;

    public string Value => owner.Text;

    public void SetValue(string value) => owner.Text = value;

    public override object? GetPattern(PatternInterface patternInterface) =>
        patternInterface == PatternInterface.Value ? this : base.GetPattern(patternInterface);
}
```

## Documentation

- [Accessibility](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/platform/accessibility.md)

## License

MIT license. External libraries keep their own licenses.
Parts adapt source from [dotnet/wpf](https://github.com/dotnet/wpf) (MIT, .NET Foundation and Contributors).
The package holds the notices in `licenses/NOTICE.txt` and `licenses/DOTNET-WPF-LICENSE.txt`.
