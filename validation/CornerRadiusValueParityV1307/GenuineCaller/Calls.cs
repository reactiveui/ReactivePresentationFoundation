using System.Windows;

public static class CornerRadiusReferenceCalls
{
    public static string Text(double a, double b, double c, double d) => new CornerRadius(a, b, c, d).ToString();
    public static int Hash(double a, double b, double c, double d) => new CornerRadius(a, b, c, d).GetHashCode();
    public static string Mutate()
    {
        var value = new CornerRadius(9);
        value.TopLeft = 1.5;
        value.TopRight = 2.25;
        value.BottomRight = 3.75;
        value.BottomLeft = 4.5;
        return value.ToString();
    }
}
