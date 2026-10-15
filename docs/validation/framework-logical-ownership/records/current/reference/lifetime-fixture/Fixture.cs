using System.Collections;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Windows;

public static class LogicalLifetimeReferenceFixture
{
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int Verify()
    {
        var (child, oldOwner) = CreateRemovedOwner();
        var (owner, removedChild) = CreateRemovedChild();
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        var oldOwnerReleased = !oldOwner.IsAlive;
        var removedChildReleased = !removedChild.IsAlive;
        GC.KeepAlive(child);
        GC.KeepAlive(owner);
        Console.WriteLine(JsonSerializer.Serialize(new { oldOwnerReleased, removedChildReleased, scope = "Retained child/new owner must release masked former owner; retained old owner must release removed child" }));
        return oldOwnerReleased && removedChildReleased ? 31 : 1;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (FrameworkElement Child, WeakReference OldOwner) CreateRemovedOwner()
    {
        var oldOwner = new LogicalOwner();
        oldOwner.DataContext = oldOwner;
        var child = new FrameworkElement { DataContext = "local mask" };
        oldOwner.Attach(child);
        if (!ReferenceEquals(child.Parent, oldOwner) || oldOwner.Count != 1) throw new InvalidOperationException("The initial logical graph was not adopted.");
        oldOwner.Detach(child);
        var newOwner = new LogicalOwner { DataContext = "new owner" };
        newOwner.Attach(child);
        if (!ReferenceEquals(child.Parent, newOwner) || oldOwner.Count != 0 || newOwner.Count != 1) throw new InvalidOperationException("The replacement logical graph is incoherent.");
        return (child, new WeakReference(oldOwner));
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (LogicalOwner Owner, WeakReference RemovedChild) CreateRemovedChild()
    {
        var owner = new LogicalOwner { DataContext = "owner" };
        var child = new FrameworkElement();
        owner.Attach(child);
        if (!ReferenceEquals(child.Parent, owner) || owner.Count != 1) throw new InvalidOperationException("The initial logical graph was not adopted.");
        owner.Detach(child);
        if (child.Parent is not null || owner.Count != 0) throw new InvalidOperationException("The removed logical graph is incoherent.");
        return (owner, new WeakReference(child));
    }

    private sealed class LogicalOwner : FrameworkElement
    {
        private readonly List<object> _children = [];
        public int Count => _children.Count;
        protected override IEnumerator LogicalChildren => _children.GetEnumerator();
        public void Attach(FrameworkElement child) { _children.Add(child); AddLogicalChild(child); }
        public void Detach(FrameworkElement child) { _children.Remove(child); RemoveLogicalChild(child); }
    }
}
