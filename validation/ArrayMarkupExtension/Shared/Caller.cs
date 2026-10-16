using System;
using System.Windows.Markup;

namespace ArrayNullAdmission;

// One same physical source for the proposed genuine and actual repository-SDK compiles.
public static class Caller
{
    public static int Control() => typeof(MarkupExtension).Assembly.GetName().Name == "System.Xaml" ? 31 : -1;

    public static int NullValue() => new NullExtension().ProvideValue(serviceProvider: null!) is null ? 31 : -1;

    public static int ArrayValue()
    {
        var extension = new ArrayExtension(arrayType: typeof(int));
        extension.AddChild(value: 31);
        var value = extension.ProvideValue(serviceProvider: null!) as int[];
        var copy = new ArrayExtension(elements: new[] { 31 });
        var text = new ArrayExtension(arrayType: typeof(string));
        text.AddText(text: "sample");
        return value is { Length: 1 } && value[0] == 31 && extension.Items.Count == 1
            && extension.Type == typeof(int) && copy.Items.Count == 1
            && text.ProvideValue(null!) is string[] { Length: 1 } words && words[0] == "sample" ? 31 : -1;
    }
}
