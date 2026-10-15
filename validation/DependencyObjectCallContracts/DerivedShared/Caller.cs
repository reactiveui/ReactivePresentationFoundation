using System.Windows;
using System.Windows.Documents;
using System.Windows.Media.Animation;

namespace DependencyObjectCallContracts;

/// <summary>Uses canonical named arguments through existing derived WPF types.</summary>
public static class Caller
{
    /// <summary>Exercises the existing RPF override cascade with unchanged WPF source.</summary>
    /// <returns>The successful observation marker.</returns>
    public static int Run()
    {
        var property = DependencyProperty.RegisterAttached("NamedDerivedValue", typeof(object), typeof(Caller), new PropertyMetadata("default"));
        Freezable freezable = new DoubleAnimation();
        freezable.SetValue(dp: property, value: "freezable");
        Require(Equals(freezable.GetValue(dp: property), "freezable"));

        var element = new FrameworkElement();
        element.SetValue(dp: property, value: "element");
        Require(Equals(element.GetValue(dp: property), "element"));
        element.ClearValue(dp: property);
        Require(Equals(element.GetValue(dp: property), "default"));

        var content = new FrameworkContentElement();
        content.SetValue(dp: property, value: "content");
        Require(Equals(content.GetValue(dp: property), "content"));
        content.ClearValue(dp: property);
        Require(Equals(content.GetValue(dp: property), "default"));

        TextElement text = new Run();
        text.SetValue(dp: property, value: "text");
        Require(Equals(text.GetValue(dp: property), "text"));
        text.ClearValue(dp: property);
        Require(Equals(text.GetValue(dp: property), "default"));
        return 31;
    }

    private static void Require(bool condition)
    {
        if (!condition)
        {
            throw new InvalidOperationException("Canonical derived named-argument observation failed.");
        }
    }
}
