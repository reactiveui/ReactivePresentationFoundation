using System.Collections;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;

namespace NameScopes.ReferenceFixture;

public class DerivedScope : NameScope { }

public static class Calls
{
    public static int Dictionary()
    {
        INameScopeDictionary scope = new DerivedScope();
        var first = new object();
        scope.RegisterName("First", first);
        if (!ReferenceEquals(scope.FindName("First"), first) || scope.Count != 1 || scope.IsReadOnly) return 1;
        if (scope.FindName(null!) is not null || scope.FindName("") is not null) return 2;
        if (!scope.TryGetValue("First", out var found) || !ReferenceEquals(found, first)) return 3;
        var pairs = new KeyValuePair<string, object>[2];
        scope.CopyTo(pairs, 1);
        if (pairs[1].Key != "First" || !ReferenceEquals(pairs[1].Value, first)) return 4;
        if (scope.Remove(new KeyValuePair<string, object>("First", new object())) || !scope.Contains(new KeyValuePair<string, object>("First", first))) return 5;
        if (((IEnumerable)scope).GetEnumerator() is null || scope.Keys.Count != 1 || scope.Values.Count != 1) return 6;
        if (!scope.Remove(new KeyValuePair<string, object>("First", first)) || scope.Count != 0) return 7;
        scope.Add("Second", first);
        scope.Clear();
        return scope.Count == 0 ? 31 : 8;
    }

    public static int Attached()
    {
        var root = new StackPanel();
        var child = new Border();
        root.Children.Add(child);
        var scope = new NameScope();
        NameScope.SetNameScope(root, scope);
        var value = new object();
        child.RegisterName("Shared", value);
        if (!ReferenceEquals(NameScope.GetNameScope(root), scope) || !ReferenceEquals(scope.FindName("Shared"), value) || !ReferenceEquals(child.FindName("Shared"), value)) return 1;
        child.UnregisterName("Shared");
        if (scope.FindName("Shared") is not null) return 2;
        var inner = new NameScope();
        NameScope.SetNameScope(child, inner);
        root.RegisterName("Outer", value);
        child.RegisterName("Inner", value);
        return child.FindName("Outer") is null && ReferenceEquals(inner.FindName("Inner"), value) ? 31 : 3;
    }

    public static object CreateElement() => new FrameworkElement();
    public static object CreateScope() => new NameScope();
}
