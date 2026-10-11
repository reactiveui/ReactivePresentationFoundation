using System.Windows.Controls;
using OperationsDashboard.Controls;

namespace DecoratorContent;

public partial class MainWindow
{
    public ShiftThemeDictionary Theme { get; }

    public bool ThemePreparedBeforeMeasure { get; }

    public bool VerifyThemeResources() =>
        Resources.MergedDictionaries.Contains(Theme) && FindName("ImplicitFrame") is Border frame &&
        ReferenceEquals(frame.Background, Theme.Surface) && ReferenceEquals(frame.BorderBrush, Theme.Accent);
}
