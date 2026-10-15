using System.Windows;
using System.Windows.Media;

namespace OperationsDashboard.Controls;

public partial class ShiftThemeDictionary : ResourceDictionary
{
    public const string SurfaceKey = "ShiftSurface";
    public const string AccentKey = "ShiftAccent";

    public ShiftThemeDictionary() => InitializeComponent();

    public int AccentUpdates { get; private set; }

    public SolidColorBrush Surface => (SolidColorBrush)this[SurfaceKey];

    public SolidColorBrush Accent => (SolidColorBrush)this[AccentKey];

    public void SetAccent(Color color)
    {
        this[AccentKey] = new SolidColorBrush(color);
        AccentUpdates++;
    }
}
