using System;
using System.Windows.Media;

public static class Consumer
{
    public static object Run(ColorConverter converter) =>
        converter.CanConvertFrom(context: null, sourceType: typeof(string));
}
