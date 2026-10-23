#nullable enable
using System;
using System.Windows.Media;
public static class StreamContractCaller
{
    public static void CompileNullableCalls()
    {
        StreamGeometry stream = new();
        using StreamGeometryContext context = stream.Open();
        context.BeginFigure(default, true, false);
        context.PolyLineTo(null, true, false);
        context.PolyBezierTo(null, true, false);
        context.PolyQuadraticBezierTo(null, true, false);
        _ = stream.Clone();
        _ = stream.CloneCurrentValue();
    }
}
