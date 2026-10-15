using System.Reflection;
using System.Windows;

namespace NameCompatibilityFixture;

public static partial class KnownSignatureGaps
{
    private const int Success = 31;
    public static int ThicknessNamedArguments()
    {
        var value = new Thickness(right: 3, left: 1, bottom: 4, top: 2);
        return Is(value, 1, 2, 3, 4) ? Success : 0;
    }

    public static int CornerRadiusNamedArguments()
    {
        var value = new CornerRadius(bottomLeft: 4, topRight: 2, bottomRight: 3, topLeft: 1);
        return Is(value, 1, 2, 3, 4) ? Success : 0;
    }

    public static int ThicknessOrdinarySetters()
    {
        Thickness value = default;
        value.Left = 1; value.Top = 2; value.Right = 3; value.Bottom = 4;
        var snapshot = value;
        value.Left += 10; value.Bottom = 9;
        return Is(snapshot, 1, 2, 3, 4) && Is(value, 11, 2, 3, 9) ? Success : 0;
    }

    public static int CornerRadiusOrdinarySetters()
    {
        CornerRadius value = default;
        value.TopLeft = 1; value.TopRight = 2; value.BottomRight = 3; value.BottomLeft = 4;
        var snapshot = value;
        value.TopLeft += 10; value.BottomLeft = 9;
        return Is(snapshot, 1, 2, 3, 4) && Is(value, 11, 2, 3, 9) ? Success : 0;
    }

    public static int DefaultsUniformAndValueEquality()
    {
        Thickness emptyThickness = default;
        CornerRadius emptyRadius = default;
        var t = new Thickness(2);
        var tOther = new Thickness(2, 2, 2, 2);
        var r = new CornerRadius(3);
        var rOther = new CornerRadius(3, 3, 3, 3);
        return Is(emptyThickness, 0, 0, 0, 0) && Is(emptyRadius, 0, 0, 0, 0)
            && t == tOther && !(t != tOther) && t.Equals(tOther) && t.Equals((object)tOther)
            && r == rOther && !(r != rOther) && r.Equals(rOther) && r.Equals((object)rOther)
            && !t.Equals(null) && !r.Equals(null) && !t.Equals((object)r)
            && t.GetHashCode() == tOther.GetHashCode() && r.GetHashCode() == rOther.GetHashCode()
            && t != new Thickness(2, 2, 2, 4) && r != new CornerRadius(3, 3, 3, 4) ? Success : 0;
    }

    public static int PublicMutableShape()
    {
        return Shape(typeof(Thickness), ["Left", "Top", "Right", "Bottom"], ["left", "top", "right", "bottom"])
            && Shape(typeof(CornerRadius), ["TopLeft", "TopRight", "BottomRight", "BottomLeft"], ["topLeft", "topRight", "bottomRight", "bottomLeft"]) ? Success : 0;
    }

    private static bool Is(Thickness v, double a, double b, double c, double d) => v.Left == a && v.Top == b && v.Right == c && v.Bottom == d;
    private static bool Is(CornerRadius v, double a, double b, double c, double d) => v.TopLeft == a && v.TopRight == b && v.BottomRight == c && v.BottomLeft == d;
    private static bool Shape(Type type, string[] properties, string[] parameterNames) => type.IsValueType && type.IsLayoutSequential
        && type.GetFields(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static).Length == 0
        && type.GetConstructor([typeof(double), typeof(double), typeof(double), typeof(double)])!.GetParameters().Select(p => p.Name).SequenceEqual(parameterNames)
        && properties.All(name => type.GetProperty(name)!.SetMethod!.ReturnParameter.GetRequiredCustomModifiers().Length == 0);
}
