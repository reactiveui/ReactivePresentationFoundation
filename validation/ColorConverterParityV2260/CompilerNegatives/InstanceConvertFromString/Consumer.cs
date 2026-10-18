using System.Windows.Media;

public static class Consumer
{
    public static object Run(ColorConverter converter) =>
        converter.ConvertFromString(value: "Red");
}
