using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows;
using PropertyMetadata = System.Windows.PropertyMetadata;

public sealed class ContextTests
{
    private const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Instance;
    private static readonly DependencyProperty Value = DependencyProperty.RegisterAttached("InheritedValueV1136", typeof(int), typeof(ContextTests), new FrameworkPropertyMetadata(3, FrameworkPropertyMetadataOptions.Inherits));
    private static readonly DependencyProperty Child = DependencyProperty.RegisterAttached("ChildV1136", typeof(DependencyObject), typeof(ContextTests), new PropertyMetadata(null));
    private static readonly DependencyProperty OtherChild = DependencyProperty.RegisterAttached("OtherChildV1136", typeof(DependencyObject), typeof(ContextTests), new PropertyMetadata(null));
    private static object? Context(DependencyObject value) => typeof(DependencyObject).GetProperty("InheritanceContext", Hidden)!.GetValue(value);
    private static bool Multiple(DependencyObject value) => (bool)typeof(DependencyObject).GetProperty("HasMultipleInheritanceContexts", Hidden)!.GetValue(value)!;
    private static void Check(bool value) { if (!value) throw new InvalidOperationException("Context assertion failed."); }
    private static void Notify(DependencyObject value) => typeof(DependencyObject).GetMethod("OnInheritanceContextChanged", Hidden)!.Invoke(value, [EventArgs.Empty]);
    private static void Listen(DependencyObject value, EventHandler handler, bool add = true) => typeof(DependencyObject).GetEvent("InheritanceContextChanged", Hidden)!.GetAddMethod(true)!.Invoke(value, [handler]);
    private static bool Offer(DependencyObject owner, DependencyObject? value, bool add = true) => (bool)typeof(DependencyObject).GetMethod(add ? "ProvideSelfAsInheritanceContext" : "RemoveSelfAsInheritanceContext", Hidden)!.Invoke(owner, [value, null])!;
    private static void Flag(DependencyObject value, string name, bool enabled) => typeof(DependencyObject).GetProperty(name, Hidden)!.SetValue(value, enabled);

    [Test]
    public void UniqueDuplicateDetachAndStickyAmbiguity()
    {
        var first = new DependencyObject(); var second = new DependencyObject(); var child = new Node();
        var count = 0; Listen(child, (_, _) => count++);
        first.SetValue(Child, child); first.SetValue(OtherChild, child);
        Check(ReferenceEquals(Context(child), first) && count == 1);
        first.ClearValue(OtherChild); Check(count == 1);
        first.ClearValue(Child); Check(Context(child) is null && count == 2);
        first.SetValue(Child, child); second.SetValue(Child, child);
        Check(Context(child) is null && Multiple(child) && count == 4);
        second.ClearValue(Child); first.ClearValue(Child); first.SetValue(Child, child);
        Check(Context(child) is null && Multiple(child) && count == 4);
    }

    [Test]
    public void OrdinaryObjectsRejectMentoringAndFrozenObjectsRemainDetached()
    {
        var owner = new Node(); var ordinary = new DependencyObject();
        Check(!Offer(owner, null) && !Offer(owner, null, false));
        Check(!Offer(owner, ordinary) && Context(ordinary) is null && !Multiple(ordinary));
        Check(!Offer(owner, ordinary, false));
        Flag(ordinary, "IsInheritanceContextSealed", true); Check(!Offer(owner, ordinary) && !Offer(owner, ordinary, false));
        Flag(owner, "CanBeInheritanceContext", false); Flag(ordinary, "IsInheritanceContextSealed", false);
        Check(!Offer(owner, ordinary) && !Offer(owner, ordinary, false));
        var frozen = new Node(); frozen.Freeze();
        Check(!Offer(owner, frozen) && !Offer(owner, frozen, false) && Context(frozen) is null);
        owner.Change(null, ordinary); owner.Change(ordinary, null); owner.Change(null, frozen); owner.Change(frozen, null);
        Check(Context(ordinary) is null && Context(frozen) is null);
    }

    [Test]
    public void IneligibleOwnersStillReceiveGraphChanges()
    {
        var owner = new Node(); var eligible = new Node(); var child = new Node();
        Flag(owner, "CanBeInheritanceContext", false);
        owner.SetValue(Child, child); eligible.SetValue(Child, child);
        Check(ReferenceEquals(Context(child), eligible) && !Multiple(child));
        var changes = 0; owner.Changed += (_, _) => changes++;
        child.SetValue(Value, 12); Check(changes > 0);
        owner.ClearValue(Child); eligible.ClearValue(Child); Check(Context(child) is null);
    }

    [Test]
    public void SealedContextKeepsItsFirstMentorWhileTrackingChangeOwners()
    {
        var first = new Node(); var second = new Node(); var child = new Node();
        first.SetValue(Child, child); Flag(child, "IsInheritanceContextSealed", true);
        second.SetValue(Child, child);
        Check(ReferenceEquals(Context(child), first) && !Multiple(child));
        var changes = 0; second.Changed += (_, _) => changes++;
        child.SetValue(Value, 41); Check(changes > 0);
        second.ClearValue(Child); Check(ReferenceEquals(Context(child), first));
        Flag(child, "IsInheritanceContextSealed", false);
        second.SetValue(Child, child); Check(Context(child) is null && Multiple(child));
    }

    [Test]
    public void ObservedInheritedValuesRefreshAndRespectLocalPrecedence()
    {
        var owner = new DependencyObject(); owner.SetValue(Value, 10); var child = new Node();
        var observer = new Values(); using var subscription = child.ObserveValue(Value).Subscribe(observer);
        Check(observer.Items[^1] == 3);
        owner.SetValue(Child, child); Check((int)child.GetValue(Value) == 10 && observer.Items[^1] == 10);
        owner.SetValue(Value, 20); Check(observer.Items[^1] == 20);
        child.SetValue(Value, 90); owner.SetValue(Value, 30); Check((int)child.GetValue(Value) == 90);
        child.ClearValue(Value); Check((int)child.GetValue(Value) == 30);
        owner.ClearValue(Child); Check((int)child.GetValue(Value) == 3 && observer.Items[^1] == 3);
    }

    [Test]
    public void NestedCollectionPropagatesContextAndInheritedChanges()
    {
        var owner = new DependencyObject(); owner.SetValue(Value, 10);
        var collection = new FreezableCollection<DependencyObject>(); var child = new Node(); collection.Add(child);
        var observer = new Values(); using var subscription = child.ObserveValue(Value).Subscribe(observer);
        owner.SetValue(Child, collection); Check(observer.Items[^1] == 10);
        owner.SetValue(Value, 24); Check(observer.Items[^1] == 24);
        owner.ClearValue(Child); Check(observer.Items[^1] == 3);
        var ordinary = new DependencyObject(); collection.Add(ordinary); Notify(collection); Check(Context(ordinary) is null);
        var ambiguous = new Node(); collection.Add(ambiguous); var otherOwner = new DependencyObject(); otherOwner.SetValue(Child, ambiguous);
        var notifications = 0; Listen(ambiguous, (_, _) => notifications++); Notify(collection);
        Check(notifications == 0 && Context(ambiguous) is null);
        collection.Remove(child); Check(Context(child) is null);
    }

    [Test]
    public void AmbiguityClearsInheritedValuesPermanently()
    {
        var first = new DependencyObject(); first.SetValue(Value, 11); var second = new DependencyObject(); second.SetValue(Value, 22);
        var child = new Node(); var observer = new Values(); using var subscription = child.ObserveValue(Value).Subscribe(observer);
        first.SetValue(Child, child); second.SetValue(Child, child); Check(observer.Items[^1] == 3);
        second.ClearValue(Child); Check((int)child.GetValue(Value) == 3);
    }

    [Test]
    public void CyclesAndThrowingCallbacksDoNotPoisonFutureWalks()
    {
        var first = new Node(); var second = new Node(); first.SetValue(Child, second); second.SetValue(Child, first);
        Check((int)first.GetValue(Value) == 3); Notify(first);
        var count = 0; EventHandler callback = (_, _) => { count++; if (count == 1) throw new InvalidOperationException("probe"); };
        Listen(first, callback);
        try { Notify(first); } catch (TargetInvocationException ex) when (ex.InnerException is InvalidOperationException) { }
        Notify(first); Check(count == 2);
        first.ClearValue(Child); second.ClearValue(Child);
    }

    [Test]
    public void ReentrantAncestryChangeKeepsTheNewestValue()
    {
        var first = new DependencyObject(); first.SetValue(Value, 10); var second = new DependencyObject(); second.SetValue(Value, 20);
        var child = new Node(); var observer = new Values(); using var subscription = child.ObserveValue(Value).Subscribe(observer);
        var once = false; Listen(child, (_, _) => { if (!once) { once = true; first.ClearValue(Child); second.SetValue(Child, child); } });
        first.SetValue(Child, child);
        Check(ReferenceEquals(Context(child), second));
        Check((int)child.GetValue(Value) == 20);
    }

    [Test]
    public void ReentrantValueChangeFromTheSameMentorRefreshesObservedDescendants()
    {
        var owner = new DependencyObject(); owner.SetValue(Value, 10);
        var child = new Node(); var grandchild = new Node(); child.SetValue(Child, grandchild);
        owner.SetValue(Child, child);
        var observer = new Values { Next = value => { if (value == 20) owner.SetValue(Value, 30); } };
        var descendant = new Values();
        using var subscription = child.ObserveValue(Value).Subscribe(observer);
        using var nestedSubscription = grandchild.ObserveValue(Value).Subscribe(descendant);
        owner.SetValue(Value, 20);
        Check((int)owner.GetValue(Value) == 30 && (int)child.GetValue(Value) == 30);
        Check(observer.Items[^1] == 30 && descendant.Items[^1] == 30);
        Check(ReferenceEquals(Context(child), owner));
    }

    [Test]
    public void ReentrantChildReplacementDuringDetachKeepsTheNewestOwnership()
    {
        var owner = new DependencyObject(); var first = new Node(); var displaced = new Node(); var newest = new Node();
        owner.SetValue(Child, first);
        Listen(first, (_, _) => { if (Context(first) is null) owner.SetValue(Child, newest); });
        owner.SetValue(Child, displaced);
        Check(ReferenceEquals(owner.GetValue(Child), newest));
        Check(Context(first) is null && Context(displaced) is null && ReferenceEquals(Context(newest), owner));
        owner.ClearValue(Child);
        Check(Context(newest) is null && Context(displaced) is null);
    }

    [Test]
    public void ReentrantChildReplacementReturningToThePendingChildAddsOnlyOneLink()
    {
        var owner = new DependencyObject(); var first = new Node(); var next = new Node(); var intermediate = new Node();
        owner.SetValue(Child, first);
        Listen(first, (_, _) => { if (Context(first) is null) { owner.SetValue(Child, intermediate); owner.SetValue(Child, next); } });
        owner.SetValue(Child, next);
        Check(ReferenceEquals(owner.GetValue(Child), next) && ReferenceEquals(Context(next), owner));
        Check(Context(first) is null && Context(intermediate) is null);
        owner.ClearValue(Child);
        Check(Context(next) is null);
    }

    [Test]
    public void ReentrantClearDuringDetachDoesNotRestoreThePendingChild()
    {
        var owner = new DependencyObject(); var first = new Node(); var next = new Node();
        owner.SetValue(Child, first);
        Listen(first, (_, _) => { if (Context(first) is null) owner.ClearValue(Child); });
        owner.SetValue(Child, next);
        Check(owner.GetValue(Child) is null && Context(first) is null && Context(next) is null);
    }

    [Test]
    public void FreezeAndCloneDoNotCarryMutableContext()
    {
        var owner = new DependencyObject(); owner.SetValue(Value, 17); var child = new Node(); owner.SetValue(Child, child);
        Check((int)child.GetValue(Value) == 17);
        var clone = child.Clone(); Check(Context(clone) is null && (int)clone.GetValue(Value) == 3);
        child.Freeze(); Check(Context(child) is null && child.Dispatcher is null && (int)child.GetValue(Value) == 17);
        owner.SetValue(Value, 25); Check((int)child.GetValue(Value) == 17);
        owner.ClearValue(Child);
    }

    [Test]
    public void ContextListsRemainWeakAndAmbiguitySurvivesCollection()
    {
        var child = new Node(); var owners = AttachTemporaryOwners(child);
        for (var index = 0; index < 8 && owners.Any(reference => reference.IsAlive); index++) { GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); }
        Check(owners.All(reference => !reference.IsAlive) && Context(child) is null && Multiple(child));
        var next = new DependencyObject(); next.SetValue(Child, child); Check(Context(child) is null);
    }

    [Test]
    public void SingletonContextRetainsItsMentorUntilDetach()
    {
        var child = new Node(); var owner = AttachTemporaryOwner(child);
        for (var index = 0; index < 3; index++) { GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); }
        Check(owner.IsAlive && Context(child) is not null && (int)child.GetValue(Value) == 17);
        DetachTemporaryOwner(child);
        for (var index = 0; index < 8 && owner.IsAlive; index++) { GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); }
        Check(!owner.IsAlive && Context(child) is null && (int)child.GetValue(Value) == 3);
    }

    [Test]
    public void DuplicateContextConvertsToWeakListWithoutReturningToSingleton()
    {
        var child = new Node(); var owner = AttachTemporaryDuplicateOwner(child);
        for (var index = 0; index < 8 && owner.IsAlive; index++) { GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); }
        Check(!owner.IsAlive && Context(child) is null && !Multiple(child));
        var replacement = AttachTemporaryOwner(child);
        for (var index = 0; index < 8 && replacement.IsAlive; index++) { GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); }
        Check(!replacement.IsAlive && Context(child) is null && !Multiple(child));
        GC.KeepAlive(child);
    }

    [Test]
    public void ProtectedChildRemovalRequiresAMatchingMutableContext()
    {
        var owner = new Node(); var child = new Node();
        var rejected = false;
        try { owner.Change(child, null); }
        catch (ArgumentException) { rejected = true; }
        Check(rejected);
        owner.Change(null, child);
        owner.Change(child, null);
        rejected = false;
        try { owner.Change(child, null); }
        catch (ArgumentException) { rejected = true; }
        Check(rejected);
        child.Freeze();
        owner.Change(child, null);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference[] AttachTemporaryOwners(Node child)
    {
        var first = new DependencyObject(); var second = new DependencyObject(); first.SetValue(Child, child); second.SetValue(Child, child);
        return [new(first), new(second)];
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference AttachTemporaryOwner(Node child)
    {
        var owner = new DependencyObject(); owner.SetValue(Value, 17); owner.SetValue(Child, child); return new(owner);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void DetachTemporaryOwner(Node child) => ((DependencyObject)Context(child)!).ClearValue(Child);

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference AttachTemporaryDuplicateOwner(Node child)
    {
        var owner = new DependencyObject(); owner.SetValue(Child, child); owner.SetValue(OtherChild, child);
        owner.ClearValue(OtherChild); return new(owner);
    }

    public sealed class Node : Freezable
    {
        public void Change(DependencyObject? before, DependencyObject? after) => OnFreezablePropertyChanged(before!, after!);
        protected override Freezable CreateInstanceCore() => new Node();
    }

    private sealed class Values : IObserver<object?>
    {
        internal List<int> Items { get; } = [];
        internal Action<int>? Next { get; init; }
        public void OnNext(object? value) { Items.Add((int)value!); Next?.Invoke((int)value!); }
        public void OnError(Exception error) => throw error;
        public void OnCompleted() { }
    }
}
