using System.Windows;
using System.Windows.Controls;

public static class TextBoxWrappingReferenceCaller
{
    public static void Verify()
    {
        var box = new TextBox();
        Require(box.TextWrapping == TextWrapping.NoWrap, "constructor default NoWrap");
        DependencyProperty property = TextBox.TextWrappingProperty;
        Require(ReferenceEquals(property, TextBlock.TextWrappingProperty), "shared dependency property identity");
        foreach (var value in new[] { TextWrapping.NoWrap, TextWrapping.Wrap, TextWrapping.WrapWithOverflow })
        {
            box.TextWrapping = value;
            Require(box.TextWrapping == value, "CLR accessor round trip " + value);
            Require(Equals(box.GetValue(property), value), "dependency property round trip " + value);
        }
        var rejected = false;
        try { box.TextWrapping = (TextWrapping)12345; }
        catch (ArgumentException) { rejected = true; }
        Require(rejected, "invalid enum rejected by setter");
        rejected = false;
        try { box.SetValue(property, (TextWrapping)(-1)); }
        catch (ArgumentException) { rejected = true; }
        Require(rejected, "invalid enum rejected by SetValue");
    }

    private static void Require(bool condition, string label)
    {
        if (!condition) throw new InvalidOperationException(label);
    }
}
