#nullable enable
using System;
using System.Windows;
using System.Windows.Media;
public static class MatrixCaller
{
    public static void CompileCalls()
    {
        Matrix first = default;
        first.Skew(0, 0);
        first.Translate(1, 0);
        Matrix second = Matrix.Multiply(first, Matrix.Identity);
        _ = second.Transform(default(Point));
        _ = second.Transform(default(Vector));
        _ = ((IFormattable)second).ToString(null, null);
    }
}
