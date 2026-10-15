using System.Text.Json;
using System.Windows.Media;

namespace GeneratedPageNamesFixture;

/// <summary>Checks names after actual InitializeComponent and before any layout request.</summary>
public static class Entry
{
    /// <summary>Controls successful component/field/content loading independently of namescope lookup.</summary>
    public static int ProbeGeneratedFieldsControl()
    {
        var page = new NamesPage();
        var passed = ReferenceEquals(page.RootScope, page) && ReferenceEquals(page.DeferredOwner.Content, page.DeferredSource) && ReferenceEquals(page.DeferredSource.Parent, page.DeferredOwner) && VisualTreeHelper.GetParent(page.DeferredSource) is null && page.DeferredSource.Text == "initial";
        Console.WriteLine(JsonSerializer.Serialize(new { scope = "Actual compiled Page before requested layout.", passed, rootFieldExact = ReferenceEquals(page.RootScope, page), contentExact = ReferenceEquals(page.DeferredOwner.Content, page.DeferredSource), logicalParentExact = ReferenceEquals(page.DeferredSource.Parent, page.DeferredOwner), sourceVisualParentNull = VisualTreeHelper.GetParent(page.DeferredSource) is null }));
        return passed ? 31 : 1;
    }

    /// <summary>Requires loaded-page registration of the root and unmaterialized logical content.</summary>
    public static int ProbeNamesBeforeLayout()
    {
        var page = new NamesPage();
        var root = ReferenceEquals(page.FindName("RootScope"), page);
        var owner = ReferenceEquals(page.FindName("DeferredOwner"), page.DeferredOwner);
        var source = ReferenceEquals(page.FindName("DeferredSource"), page.DeferredSource);
        var unmaterialized = VisualTreeHelper.GetParent(page.DeferredSource) is null;
        Console.WriteLine(JsonSerializer.Serialize(new { root, owner, source, unmaterialized }));
        return root && owner && source && unmaterialized ? 31 : 1;
    }

    /// <summary>Requires the original registration key to survive changing the object's Name.</summary>
    public static int ProbeOriginalNameAlias()
    {
        var page = new NamesPage();
        var original = page.DeferredSource.Name;
        try
        {
            page.DeferredSource.Name = "RenamedAfterLoad";
            var originalKeyExact = ReferenceEquals(page.FindName("DeferredSource"), page.DeferredSource);
            var unmaterialized = VisualTreeHelper.GetParent(page.DeferredSource) is null;
            Console.WriteLine(JsonSerializer.Serialize(new { originalKeyExact, unmaterialized, newNameLookup = page.FindName("RenamedAfterLoad") is not null }));
            return originalKeyExact && unmaterialized ? 31 : 1;
        }
        finally
        {
            page.DeferredSource.Name = original;
        }
    }

    /// <summary>Requires a direct visual target to resolve a later logical-content source and its actual update.</summary>
    public static int ProbeForwardElementName()
    {
        var page = new NamesPage();
        var initial = page.ForwardTarget.Text;
        page.DeferredSource.Text = "updated";
        var updated = page.ForwardTarget.Text;
        var unmaterialized = VisualTreeHelper.GetParent(page.DeferredSource) is null;
        Console.WriteLine(JsonSerializer.Serialize(new { initial, updated, unmaterialized }));
        return initial == "initial" && updated == "updated" && unmaterialized ? 31 : 1;
    }
}
