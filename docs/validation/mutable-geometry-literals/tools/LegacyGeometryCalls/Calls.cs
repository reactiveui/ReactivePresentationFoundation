using System.Windows;

namespace NameCompatibilityFixture;

public static class KnownSignatureGaps
{
    public static int OldInitSetterCalls()
    {
        var thickness = new Thickness { Left = 1, Top = 2, Right = 3, Bottom = 4 };
        var radius = new CornerRadius { TopLeft = 1, TopRight = 2, BottomRight = 3, BottomLeft = 4 };
        return (thickness.Left, thickness.Top, thickness.Right, thickness.Bottom).Equals((1d, 2d, 3d, 4d))
            && (radius.TopLeft, radius.TopRight, radius.BottomRight, radius.BottomLeft).Equals((1d, 2d, 3d, 4d)) ? 31 : 0;
    }

    public static int OldDeconstructCalls()
    {
        var (left, top, right, bottom) = new Thickness(1, 2, 3, 4);
        var (topLeft, topRight, bottomRight, bottomLeft) = new CornerRadius(1, 2, 3, 4);
        return (left, top, right, bottom).Equals((1d, 2d, 3d, 4d)) && (topLeft, topRight, bottomRight, bottomLeft).Equals((1d, 2d, 3d, 4d)) ? 31 : 0;
    }
}
