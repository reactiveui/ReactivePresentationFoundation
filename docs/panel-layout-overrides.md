# Panel layout overrides

`StackPanel`, `WrapPanel`, `DockPanel`, `Grid` and `Canvas` do their layout in `MeasureOverride` and `ArrangeOverride`, as in WPF.
A panel derived from one of them can therefore override either method, and `base.MeasureOverride` and `base.ArrangeOverride`
run the layout of the base panel:

```csharp
public class PaddedStackPanel : StackPanel
{
    protected override Size MeasureOverride(Size constraint)
    {
        var stacked = base.MeasureOverride(constraint);
        return new Size(stacked.Width + 8, stacked.Height + 8);
    }
}
```

Before this, these panels did their layout one level lower, in `MeasureCore` and `ArrangeCore`, so an override in a derived panel
was never called. `ToolBarPanel`, which derives from `StackPanel`, calls its base the same way.

Verified on Linux. Not verified on Windows or macOS.
