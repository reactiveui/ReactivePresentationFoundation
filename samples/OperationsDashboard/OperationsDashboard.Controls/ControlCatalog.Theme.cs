namespace OperationsDashboard.Controls;

public sealed partial class ControlCatalog
{
    public ShiftThemeDictionary Theme { get; }

    public bool VerifyThemeResources() =>
        Resources.MergedDictionaries.Contains(Theme) && FindName("CatalogDecoratorFrame") is System.Windows.Controls.Border frame &&
        ReferenceEquals(frame.Background, Theme.Surface) && ReferenceEquals(frame.BorderBrush, Theme.Accent);
}
