#nullable enable
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace VisualParentCompatibility;

public static class Entry
{
    public static int AttachAndDetach()
    {
        var context = new object();
        var owner = new Decorator { DataContext = context };
        var child = new RecordedDecorator();
        owner.Child = child;
        var attached = child.OldParents.Count == 1 && child.OldParents[0] is null &&
            ReferenceEquals(child.ActualParents[0], owner) && child.BaseCalls == 1 &&
            ReferenceEquals(child.Parent, owner) && ReferenceEquals(child.DataContext, context);
        owner.Child = null;
        return attached && child.OldParents.Count == 2 && ReferenceEquals(child.OldParents[1], owner) &&
            child.ActualParents[1] is null && child.BaseCalls == 2 && child.Parent is null &&
            VisualTreeHelper.GetParent(child) is null && child.DataContext is null ? 31 : 1;
    }

    public static int ReplaceAndClear()
    {
        var owner = new Decorator();
        var first = new RecordedDecorator();
        var second = new RecordedDecorator();
        owner.Child = first;
        owner.Child = second;
        var replaced = ReferenceEquals(owner.Child, second) && first.OldParents.Count == 2 &&
            first.OldParents[0] is null && ReferenceEquals(first.OldParents[1], owner) &&
            first.ActualParents[1] is null && first.BaseCalls == 2 && first.Parent is null &&
            second.OldParents.Count == 1 && second.OldParents[0] is null &&
            ReferenceEquals(second.ActualParents[0], owner) && second.BaseCalls == 1 &&
            ReferenceEquals(second.Parent, owner);
        owner.Child = null;
        return replaced && second.OldParents.Count == 2 && ReferenceEquals(second.OldParents[1], owner) &&
            second.ActualParents[1] is null && second.BaseCalls == 2 && second.Parent is null ? 31 : 1;
    }

    public static int OriginalStrictOverride()
    {
        var owner = new Decorator();
        var child = new OrdinaryParentOverride();
        owner.Child = child;
        var attached = child.LastOldParent is null && ReferenceEquals(VisualTreeHelper.GetParent(child), owner);
        owner.Child = null;
        return attached && ReferenceEquals(child.LastOldParent, owner) && child.Parent is null ? 31 : 1;
    }

    private sealed class RecordedDecorator : Decorator
    {
        internal List<DependencyObject?> OldParents { get; } = new();

        internal List<DependencyObject?> ActualParents { get; } = new();

        internal int BaseCalls { get; private set; }

        protected override void OnVisualParentChanged(DependencyObject oldParent)
        {
            OldParents.Add(oldParent);
            ActualParents.Add(VisualTreeHelper.GetParent(this));
            base.OnVisualParentChanged(oldParent);
            BaseCalls++;
        }
    }
}
