using System.Windows;
using MutableGeometry.Example;

namespace NameCompatibilityFixture;

public static class KnownSignatureGaps
{
    public static int SharedSdkExampleFactory()
    {
        var border = GeometryExample.CreateBorder();
        return border.Padding == new Thickness(16, 8, 12, 8)
            && border.CornerRadius == new CornerRadius(8, 8, 3, 3)
            && border.BorderThickness == new Thickness(2, 1, 2, 1) ? 31 : 0;
    }
}
