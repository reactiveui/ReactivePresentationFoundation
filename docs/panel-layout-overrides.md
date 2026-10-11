# Layout overrides

Every built-in element lays out in `MeasureOverride` and `ArrangeOverride`, as in WPF. An element derived from one of them can
override either method, and `base.MeasureOverride` and `base.ArrangeOverride` run the layout of the base element:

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

Converted so far:

- Panels: `StackPanel`, `WrapPanel`, `DockPanel`, `Grid`, `Canvas` and `ToolBarPanel`.
- Controls: `TextBlock`, `Image`, `CheckBox`, `RadioButton`, `TextBox`, `RichTextBox`, `PasswordBox`, `DatePickerTextBox`, `Slider`,
  `ProgressBar`, `ScrollViewer`, `TabControl`, `TabItem`, `Expander`, `GroupBox`, `ComboBox`, `ListBox`, `Separator`, `MenuItem`
  and `ItemsPresenter`.
- Removed pass-through overrides: `Border`, `ItemsControl`, `HeaderedContentControl` and `HeaderedItemsControl` no longer
  override `MeasureCore` and `ArrangeCore`.

Before this, these elements did their layout one level lower, in `MeasureCore` and `ArrangeCore`, so an override of
`MeasureOverride` or `ArrangeOverride` in a derived element was never called, or only on some code paths. Their
`ArrangeOverride` returns the size it was given.

Verified on Linux. Not verified on Windows or macOS.
