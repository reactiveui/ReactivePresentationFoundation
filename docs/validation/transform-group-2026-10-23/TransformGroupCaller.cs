#nullable enable
using System.Windows.Media;
public static class TransformGroupCaller
{
    public static void CompileNullableCalls()
    {
        TransformGroup group = new() { Children = null };
        _ = group.Clone();
        _ = group.CloneCurrentValue();
        _ = group.Value;
    }
}
