using System.Windows;
using System.Windows.Documents;

public static class FrameworkContentResourcesReferenceCaller
{
    public static void Run()
    {
        var parent = new Paragraph();
        var child = new Run("resource consumer");
        parent.Inlines.Add(child);
        Equal(false, parent.ShouldSerializeResources());
        var original = parent.Resources;
        Equal(original, parent.Resources);
        parent.Resources["key"] = "ancestor";
        Equal(true, parent.ShouldSerializeResources());
        Equal("ancestor", child.FindResource("key"));
        child.Resources["key"] = null;
        Equal(null, child.FindResource("key"));
        child.Resources.Clear();
        Equal("ancestor", child.TryFindResource("key"));
        parent.Resources = new ResourceDictionary { ["key"] = "replacement" };
        Equal("replacement", child.FindResource("key"));
        parent.Resources = parent.Resources;
        Equal("replacement", child.FindResource("key"));
        parent.Resources = null;
        Equal(null, child.TryFindResource("key"));
        if (ReferenceEquals(original, parent.Resources)) throw new Exception("Clearing resurrected the old dictionary.");
        Throws<ArgumentNullException>(() => child.FindResource(null));
        Throws<ArgumentNullException>(() => child.TryFindResource(null));
        Throws<ResourceReferenceKeyNotFoundException>(() => child.FindResource("missing"));
        var merge = new ResourceDictionary { ["merged"] = 7 };
        parent.Resources!.MergedDictionaries.Add(merge);
        Equal(false, parent.ShouldSerializeResources());
        Equal(7, child.FindResource("merged"));
    }

    public static void Equal(object? expected, object? actual)
    {
        if (!Equals(expected, actual)) throw new Exception($"Expected '{expected}', got '{actual}'.");
    }

    public static T Throws<T>(Action action) where T : Exception
    {
        try { action(); }
        catch (T error) { return error; }
        throw new Exception("Expected " + typeof(T).Name);
    }
}
