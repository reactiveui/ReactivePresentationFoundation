using System.Collections;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ContentControlLogicalFixture;

/// <summary>Ordinary Microsoft-reference callers for bounded RPF logical-content policies.</summary>
public static class Entry
{
    /// <summary>Controls the existing direct visual materialization independently of the new hook.</summary>
    public static int ProbeExistingMaterializedVisual()
    {
        var passed = true;
        foreach (var owner in Owners())
        {
            var child = new Border { Width = 17, Height = 11 };
            owner.Content = child;
            owner.Measure(new(80, 60));
            owner.Arrange(new(0, 0, 80, 60));
            passed &= ReferenceEquals(owner.Content, child) && ReferenceEquals(VisualTreeHelper.GetParent(child), owner) &&
                child.RenderSize.Width > 0 && child.RenderSize.Height > 0;
            owner.Content = null;
            passed &= VisualTreeHelper.GetParent(child) is null;
        }

        return passed ? 31 : 1;
    }

    /// <summary>Checks actual FE logical adoption, inherited context, replacement and removal.</summary>
    public static int ProbeFrameworkElementOwnership()
    {
        var passed = true;
        foreach (var owner in Owners())
        {
            var context = new object();
            owner.DataContext = context;
            var first = new Border();
            var next = new Border();
            owner.Content = first;
            var adopted = ReferenceEquals(first.Parent, owner) && ReferenceEquals(first.DataContext, context);
            owner.Content = next;
            var replaced = first.Parent is null && ReferenceEquals(next.Parent, owner) && ReferenceEquals(next.DataContext, context);
            owner.Content = null;
            var cleared = next.Parent is null;
            Console.WriteLine(JsonSerializer.Serialize(new { owner = owner.GetType().Name, adopted, replaced, cleared }));
            passed &= adopted && replaced && cleared;
        }

        return passed ? 31 : 1;
    }

    /// <summary>Checks nonvisual FCE ownership, inherited context and clear on CC and UC.</summary>
    public static int ProbeFrameworkContentElementOwnership()
    {
        var passed = true;
        foreach (var owner in Owners())
        {
            var context = new object();
            owner.DataContext = context;
            var first = new ContentNode();
            var next = new ContentNode();
            owner.Content = first;
            var adopted = ReferenceEquals(first.Parent, owner) && ReferenceEquals(first.DataContext, context);
            owner.Content = next;
            var replaced = first.Parent is null && ReferenceEquals(next.Parent, owner) && ReferenceEquals(next.DataContext, context);
            owner.Content = null;
            var cleared = next.Parent is null;
            Console.WriteLine(JsonSerializer.Serialize(new { owner = owner.GetType().Name, adopted, replaced, cleared }));
            passed &= adopted && replaced && cleared;
        }

        return passed ? 31 : 1;
    }

    /// <summary>Uses an ordinary protected CC override and inherited logical-children getter.</summary>
    public static int ProbeContentControlOverride() => ObserveOverride(new ObservedContentControl());

    /// <summary>Uses the same ordinary protected override inherited through UserControl.</summary>
    public static int ProbeUserControlOverride() => ObserveOverride(new ObservedUserControl());

    /// <summary>Enumerates actual data content through an accessor with no content-change override.</summary>
    public static int ProbeInheritedLogicalChildrenData()
    {
        var owner = new LogicalAccessControl();
        var data = new object();
        owner.Content = data;
        var first = owner.Snapshot();
        owner.Content = "logical data";
        var second = owner.Snapshot();
        owner.Content = null;
        var final = owner.Snapshot();
        Console.WriteLine(JsonSerializer.Serialize(new { firstCount = first.Length, secondCount = second.Length, finalCount = final.Length }));
        return first.Length == 1 && ReferenceEquals(first[0], data) && second.Length == 1 && Equals(second[0], "logical data") && final.Length == 0 ? 31 : 1;
    }

    /// <summary>Reenters before base and requires the final current content to retain sole logical ownership.</summary>
    public static int ProbeReentryBeforeBase()
    {
        var owner = new ReentrantContentControl();
        var retired = new ContentNode();
        var current = new ContentNode();
        owner.RedirectFrom = retired;
        owner.RedirectTo = current;
        owner.Content = retired;
        var snapshot = owner.Snapshot();
        var exact = ReferenceEquals(owner.Content, current) && ReferenceEquals(current.Parent, owner) && retired.Parent is null &&
            snapshot.Length == 1 && ReferenceEquals(snapshot[0], current) && owner.Calls == 2;
        Console.WriteLine(JsonSerializer.Serialize(new { exact, owner.Calls, retiredDetached = retired.Parent is null, currentOwned = ReferenceEquals(current.Parent, owner), logicalCount = snapshot.Length }));
        return exact ? 31 : 1;
    }

    /// <summary>Confirms that an override omitting base also omits the base logical-adoption behavior.</summary>
    public static int ProbeSkippedBaseLogicalPolicy()
    {
        var owner = new NoBaseContentControl();
        var child = new ContentNode();
        owner.Content = child;
        var exact = owner.Calls == 1 && ReferenceEquals(owner.Content, child) && child.Parent is null;
        Console.WriteLine(JsonSerializer.Serialize(new { exact, owner.Calls, childUnowned = child.Parent is null }));
        return exact ? 31 : 1;
    }

    /// <summary>Copies an owned nonvisual value into a real presenter without transferring its logical owner.</summary>
    public static int ProbePresenterPreservesLogicalOwner()
    {
        var owner = new ContentControl();
        var child = new ContentNode();
        owner.Content = child;
        var before = ReferenceEquals(child.Parent, owner);
        var presenter = new ContentPresenter { Content = child };
        var copied = ReferenceEquals(presenter.Content, child) && ReferenceEquals(child.Parent, owner);
        presenter.Content = null;
        var clearedPresenter = ReferenceEquals(child.Parent, owner) && ReferenceEquals(owner.Content, child);
        owner.Content = null;
        var clearedOwner = child.Parent is null;
        Console.WriteLine(JsonSerializer.Serialize(new { before, copied, clearedPresenter, clearedOwner }));
        return before && copied && clearedPresenter && clearedOwner ? 31 : 1;
    }

    private static ContentControl[] Owners() => [new ContentControl(), new UserControl()];

    private static int ObserveOverride(IObserved owner)
    {
        var control = (ContentControl)owner;
        var first = new ContentNode();
        var data = new object();
        control.Content = first;
        var firstChildren = owner.Snapshot();
        control.Content = data;
        var dataChildren = owner.Snapshot();
        control.Content = null;
        var changes = owner.Changes;
        var exact = changes.Count == 3 && changes[0].Old is null && ReferenceEquals(changes[0].New, first) &&
            ReferenceEquals(changes[1].Old, first) && ReferenceEquals(changes[1].New, data) &&
            ReferenceEquals(changes[2].Old, data) && changes[2].New is null &&
            firstChildren.Length == 1 && ReferenceEquals(firstChildren[0], first) &&
            dataChildren.Length == 1 && ReferenceEquals(dataChildren[0], data) && owner.Snapshot().Length == 0 && first.Parent is null;
        Console.WriteLine(JsonSerializer.Serialize(new { owner = control.GetType().Name, exact, hookCalls = changes.Count, firstLogicalCount = firstChildren.Length, dataLogicalCount = dataChildren.Length }));
        return exact ? 31 : 1;
    }

    private static object[] Enumerate(IEnumerator? iterator)
    {
        var result = new List<object>();
        try
        {
            while (iterator?.MoveNext() == true)
            {
                result.Add(iterator.Current);
            }
        }
        finally
        {
            (iterator as IDisposable)?.Dispose();
        }

        return result.ToArray();
    }

    private interface IObserved
    {
        List<Change> Changes { get; }
        object[] Snapshot();
    }

    private sealed record Change(object? Old, object? New);
    private sealed class ContentNode : FrameworkContentElement;

    private sealed class LogicalAccessControl : ContentControl
    {
        internal object[] Snapshot() => Enumerate(base.LogicalChildren);
    }

    private sealed class ObservedContentControl : ContentControl, IObserved
    {
        public List<Change> Changes { get; } = [];
        public object[] Snapshot() => Enumerate(base.LogicalChildren);
        protected override void OnContentChanged(object oldContent, object newContent)
        {
            Changes.Add(new(oldContent, newContent));
            base.OnContentChanged(oldContent, newContent);
        }
    }

    private sealed class ObservedUserControl : UserControl, IObserved
    {
        public List<Change> Changes { get; } = [];
        public object[] Snapshot() => Enumerate(base.LogicalChildren);
        protected override void OnContentChanged(object oldContent, object newContent)
        {
            Changes.Add(new(oldContent, newContent));
            base.OnContentChanged(oldContent, newContent);
        }
    }

    private sealed class ReentrantContentControl : ContentControl
    {
        internal object? RedirectFrom { get; set; }
        internal object? RedirectTo { get; set; }
        internal int Calls { get; private set; }
        internal object[] Snapshot() => Enumerate(base.LogicalChildren);
        protected override void OnContentChanged(object oldContent, object newContent)
        {
            Calls++;
            if (ReferenceEquals(newContent, RedirectFrom))
            {
                Content = RedirectTo;
            }

            base.OnContentChanged(oldContent, newContent);
        }
    }

    private sealed class NoBaseContentControl : ContentControl
    {
        internal int Calls { get; private set; }
        protected override void OnContentChanged(object oldContent, object newContent) => Calls++;
    }
}
