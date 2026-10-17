using System.Collections.ObjectModel;
using System.Windows.Markup;

namespace OracleTypes;

[ContentProperty(nameof(Child))]
public class Root
{
    public string? Title { get; set; }
    public object? Child { get; set; }
    public Collection<Leaf> Children { get; } = new();
    public Dictionary<string, Leaf> Entries { get; } = new();
    protected string? ProtectedText { get; set; }
    public static void SetTag(object target, string? value) { }
    public static string? GetTag(object target) => null;
}

[ContentProperty(nameof(Text))]
public class Leaf
{
    public string? Text { get; set; }
}

public class Bag : Collection<Leaf> { }
public class Map : Dictionary<string, Leaf> { }

[MarkupExtensionReturnType(typeof(string))]
public class EchoExtension : MarkupExtension
{
    public EchoExtension() { }
    public EchoExtension(string text) => Text = text;
    [ConstructorArgument("text")]
    public string? Text { get; set; }
    public override object ProvideValue(IServiceProvider serviceProvider) => Text!;
}

[ContentProperty(nameof(Children))]
public class ContentRoot : Root { }
public class DerivedRoot : Root { }
public class GenericRoot<T> : Root { }

public class VisibilityRoot : Root
{
    protected string ProtectedGetter => "getter";
    protected internal string? ProtectedInternalText { get; set; }
    private string? PrivateText { get; set; }
}
