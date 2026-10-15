using System.Collections;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

public static class LogicalOwnershipReferenceFixture
{
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int ProbeParent() => new FrameworkElement().Parent is null ? 31 : 1;

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int ProbeHelpers()
    {
        var owner = new HelperOwner();
        var child = new FrameworkElement();
        owner.Attach(child);
        owner.Detach(child);
        return 31;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int Verify()
    {
        var owner = new LogicalOwner { DataContext = "logical-context" };
        owner.Resources["scope-value"] = "logical-resource";
        var child = new FrameworkElement();
        if (child.Parent is not null || VisualTreeHelper.GetParent(child) is not null) return 1;
        owner.Attach(child);
        if (!ReferenceEquals(child.Parent, owner) || VisualTreeHelper.GetParent(child) is not null) return 2;
        if (!Equals(child.DataContext, "logical-context") || !Equals(child.GetValue(FrameworkElement.DataContextProperty), "logical-context")) return 3;
        if (!Equals(child.TryFindResource("scope-value"), "logical-resource")) return 4;
        owner.DataContext = "changed-context";
        if (!Equals(child.DataContext, "changed-context") || !Equals(child.GetValue(FrameworkElement.DataContextProperty), "changed-context")) return 5;
        var text = "nonvisual-text";
        var content = new Run("content");
        owner.Attach(text);
        owner.Attach(content);
        if (!ReferenceEquals(content.Parent, owner)) return 6;
        var children = owner.Children();
        if (children.Length != 3 || !ReferenceEquals(children[0], child) || !ReferenceEquals(children[1], text) || !ReferenceEquals(children[2], content)) return 7;
        owner.Detach(child);
        if (child.Parent is not null || VisualTreeHelper.GetParent(child) is not null) return 8;
        if (child.DataContext is not null || child.TryFindResource("scope-value") is not null) return 9;
        owner.Detach(content);
        owner.Detach(text);
        if (content.Parent is not null || owner.Children().Length != 0) return 10;
        return 31;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int VerifyStylePrecedence()
    {
        var owner = new LogicalOwner { DataContext = "inherited-context" };
        var child = new FrameworkElement();
        owner.Attach(child);
        var style = new Style(typeof(FrameworkElement));
        style.Setters.Add(new Setter(FrameworkElement.DataContextProperty, "styled-context"));
        child.Style = style;
        if (!Equals(child.DataContext, "styled-context") || !Equals(child.GetValue(FrameworkElement.DataContextProperty), "styled-context")) return 1;
        child.DataContext = "local-context";
        owner.DataContext = "changed-inherited-context";
        if (!Equals(child.DataContext, "local-context")) return 2;
        child.ClearValue(FrameworkElement.DataContextProperty);
        if (!Equals(child.DataContext, "styled-context")) return 3;
        child.Style = null;
        if (!Equals(child.DataContext, "changed-inherited-context")) return 4;
        owner.Detach(child);
        return child.DataContext is null ? 31 : 5;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int VerifyDistinctTrees()
    {
        var owner = new LogicalOwner { DataContext = "logical-context" };
        owner.Resources["scope-value"] = "logical-resource";
        var visualOwner = new VisualOwner { DataContext = "visual-context" };
        visualOwner.Resources["scope-value"] = "visual-resource";
        var child = new FrameworkElement();
        visualOwner.Attach(child);
        if (child.Parent is not null || !ReferenceEquals(VisualTreeHelper.GetParent(child), visualOwner)) return 1;
        owner.Attach(child);
        if (!ReferenceEquals(child.Parent, owner) || !ReferenceEquals(VisualTreeHelper.GetParent(child), visualOwner)) return 2;
        if (!Equals(child.DataContext, "logical-context") || !Equals(child.TryFindResource("scope-value"), "logical-resource")) return 3;
        owner.Detach(child);
        if (child.Parent is not null || !Equals(child.DataContext, "visual-context") || !Equals(child.TryFindResource("scope-value"), "visual-resource")) return 4;
        visualOwner.Detach(child);
        return VisualTreeHelper.GetParent(child) is null && child.DataContext is null ? 31 : 5;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int MeasureConstruction()
    {
        const int iterations = 4096;
        for (var index = 0; index < iterations; index++) GC.KeepAlive(new FrameworkElement());
        var before = GC.GetAllocatedBytesForCurrentThread();
        var start = System.Diagnostics.Stopwatch.GetTimestamp();
        for (var index = 0; index < iterations; index++) GC.KeepAlive(new FrameworkElement());
        var ticks = System.Diagnostics.Stopwatch.GetTimestamp() - start;
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Console.WriteLine(JsonSerializer.Serialize(new { iterations, allocatedBytes = allocated, elapsedTicks = ticks, timestampFrequency = System.Diagnostics.Stopwatch.Frequency }));
        return 31;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int MeasureLogicalMutation()
    {
        const int iterations = 4096;
        var owner = new LogicalOwner { DataContext = "context" };
        var child = new FrameworkElement();
        for (var index = 0; index < iterations; index++) { owner.Attach(child); owner.Detach(child); }
        var before = GC.GetAllocatedBytesForCurrentThread();
        var start = System.Diagnostics.Stopwatch.GetTimestamp();
        for (var index = 0; index < iterations; index++) { owner.Attach(child); owner.Detach(child); }
        var ticks = System.Diagnostics.Stopwatch.GetTimestamp() - start;
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Console.WriteLine(JsonSerializer.Serialize(new { iterations, allocatedBytes = allocated, elapsedTicks = ticks, finalCount = owner.Children().Length, timestampFrequency = System.Diagnostics.Stopwatch.Frequency }));
        return child.Parent is null ? 31 : 1;
    }
}

public class HelperOwner : FrameworkElement
{
    public void Attach(object child) => AddLogicalChild(child);
    public void Detach(object child) => RemoveLogicalChild(child);
}

public sealed class VisualOwner : FrameworkElement
{
    private Visual? _child;
    protected override int VisualChildrenCount => _child is null ? 0 : 1;
    protected override Visual GetVisualChild(int index) => index == 0 && _child is not null ? _child : throw new ArgumentOutOfRangeException(nameof(index));
    public void Attach(Visual child) { _child = child; AddVisualChild(child); }
    public void Detach(Visual child) { _child = null; RemoveVisualChild(child); }
}

public sealed class LogicalOwner : FrameworkElement
{
    private readonly List<object> _children = new();
    protected override IEnumerator LogicalChildren => _children.GetEnumerator();
    public void Attach(object child) { _children.Add(child); AddLogicalChild(child); }
    public void Detach(object child) { _children.Remove(child); RemoveLogicalChild(child); }
    public object[] Children()
    {
        var values = new List<object>();
        var iterator = LogicalChildren;
        while (iterator.MoveNext()) values.Add(iterator.Current);
        return values.ToArray();
    }
}
