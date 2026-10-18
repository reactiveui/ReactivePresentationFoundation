using System.Windows.Media;
public static class UnsupportedLeftMultiply
{
    public static Color Call(Color value) => (float)1 * value;
}
