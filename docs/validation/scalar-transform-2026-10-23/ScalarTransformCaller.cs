#nullable enable
using System.Windows.Media;
public static class ScalarTransformCaller
{
    public static void CompileNullableCalls()
    {
        _ = new MatrixTransform().Clone();
        _ = new TranslateTransform().CloneCurrentValue();
        _ = new ScaleTransform().Clone();
        _ = new RotateTransform().CloneCurrentValue();
        _ = new SkewTransform().Clone();
    }
}
