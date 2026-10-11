using System.Windows;
using System.Windows.Media;

namespace OperationsDashboard.Controls;

public partial class ShiftThemeDictionary : ResourceDictionary
{
    public const string SurfaceKey = "ShiftSurface";
    public const string AccentKey = "ShiftAccent";

    private int _valueRequests;

    public ShiftThemeDictionary() => InitializeComponent();

    public int AccentUpdates { get; private set; }

    public int ValueRequests => System.Threading.Volatile.Read(ref _valueRequests);

    public SolidColorBrush Surface => (SolidColorBrush)this[SurfaceKey];

    public SolidColorBrush Accent => (SolidColorBrush)this[AccentKey];

    public SolidColorBrush TypedAccent => (SolidColorBrush)this[typeof(ShiftThemeDictionary)];

    public void SetAccent(Color color)
    {
        var brush = new SolidColorBrush(color);
        this[AccentKey] = brush;
        this[typeof(ShiftThemeDictionary)] = brush;
        AccentUpdates++;
    }

#nullable disable
    protected override void OnGettingValue(object key, ref object value, out bool canCache)
    {
        System.Threading.Interlocked.Increment(ref _valueRequests);
        base.OnGettingValue(key, ref value, out canCache);
    }
#nullable restore
}
