using System;
using System.Windows;
using System.Windows.Controls;

/// <summary>Requires genuine Microsoft reference signatures and checks actual portable Add behavior unchanged.</summary>
public static class CollectionReferenceFixture
{
    public static int Verify()
    {
        var panel = new StackPanel();
        var first = new Border();
        var second = new Border();
        if (panel.Children.Add(first) != 0 || panel.Children.Add(second) != 1 || panel.Children.Count != 2 || panel.Children[0] != first || panel.Children[1] != second)
            throw new InvalidOperationException("The integer-returning Add did not preserve collection order.");
        panel.Children.RemoveAt(0);
        var third = new Border();
        if (panel.Children.Add(third) != 1 || panel.Children[0] != second || panel.Children[1] != third)
            throw new InvalidOperationException("The next Add index did not reflect the actual collection.");
        var untyped = (System.Collections.IList)panel.Children;
        if (untyped.Add(new Border()) != 2 || panel.Children.Count != 3)
            throw new InvalidOperationException("The non-generic IList insertion did not retain the same order.");
        panel.Children.Clear();
        return 31;
    }
}
