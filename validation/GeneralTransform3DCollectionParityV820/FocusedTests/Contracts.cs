using System.Collections;
using System.Reflection;
using System.Windows;
using System.Windows.Media.Media3D;

public sealed class Contracts
{
    static void Require(bool condition) { if (!condition) throw new Exception("Contract failed."); }
    static T Throws<T>(Action action) where T : Exception
    {
        try { action(); } catch (T exception) { return exception; }
        throw new Exception("Expected " + typeof(T));
    }
    static TranslateTransform3D Child() => new(1, 2, 3);
    static IEnumerable<GeneralTransform3D> Yield() { yield return Child(); }

    [Test]
    public void ConstructorsMutationsAndOwnership()
    {
        Require(new GeneralTransform3DCollection(-1).Count == 0);
        Require(new GeneralTransform3DCollection(10).Count == 0);
        Throws<ArgumentNullException>(() => new GeneralTransform3DCollection((IEnumerable<GeneralTransform3D>)null!));
        Throws<ArgumentException>(() => new GeneralTransform3DCollection(new GeneralTransform3D[] { null! }));
        Require(new GeneralTransform3DCollection(Yield()).Count == 1);
        var child = Child(); var other = Child(); var c = new GeneralTransform3DCollection();
        var changes = 0; c.Changed += (_, _) => changes++;
        c.Add(child); c.Insert(0, child); c[0] = child;
        Require(changes == 3 && c.Contains(child) && c.IndexOf(child) == 0);
        child.OffsetX++; Require(changes == 4);
        Require(c.Remove(child)); child.OffsetX++; Require(changes == 6);
        c[0] = other; child.OffsetX++; Require(changes == 7);
        other.OffsetX++; Require(changes == 8);
        Require(!c.Remove(child) && !c.Remove(null!));
        c.RemoveAt(0); other.OffsetX++; Require(changes == 9);
        c.Clear(); c.Clear(); Require(changes == 11);
        Throws<ArgumentException>(() => c.Add(null!));
        Throws<ArgumentException>(() => c.Insert(0, null!));
        Throws<ArgumentException>(() => c[0] = null!);
        Throws<ArgumentOutOfRangeException>(() => c.Insert(-1, child));
        Throws<ArgumentOutOfRangeException>(() => c.RemoveAt(0));
        Throws<ArgumentOutOfRangeException>(() => _ = c[0]);
        Throws<ArgumentOutOfRangeException>(() => c[0] = child);
        c.Add(child); c.Add(child); c.Clear(); child.OffsetX++; Require(c.Count == 0);
    }

    [Test]
    public void InterfacesAndCopies()
    {
        var c = new GeneralTransform3DCollection(); IList list = c; ICollection ic = c;
        Require(!list.IsReadOnly && !list.IsFixedSize && ic.IsSynchronized && ReferenceEquals(ic.SyncRoot, c));
        Require(!((ICollection<GeneralTransform3D>)c).IsReadOnly);
        var a = Child(); var b = Child(); Require(list.Add(a) == 0); list.Insert(0, b); list[1] = b;
        Require(ReferenceEquals(list[0], b) && list.Contains(b) && list.IndexOf(b) == 0);
        Require(!list.Contains(new object()) && list.IndexOf(null) == -1);
        list.Remove(new object()); list.Remove(null);
        Throws<ArgumentNullException>(() => list.Add(null));
        Throws<ArgumentException>(() => list.Add(1));
        Throws<ArgumentException>(() => list.Insert(0, 1));
        Throws<ArgumentException>(() => list[0] = 1);
        var typed = new GeneralTransform3D[3]; c.CopyTo(typed, 1); Require(ReferenceEquals(typed[1], b));
        var objects = new object[3]; ic.CopyTo(objects, 1); Require(ReferenceEquals(objects[2], b));
        Throws<ArgumentNullException>(() => c.CopyTo(null!, 0));
        Throws<ArgumentOutOfRangeException>(() => c.CopyTo(typed, -1));
        Throws<ArgumentOutOfRangeException>(() => c.CopyTo(typed, 2));
        Throws<ArgumentNullException>(() => ic.CopyTo(null!, 0));
        Throws<ArgumentOutOfRangeException>(() => ic.CopyTo(objects, -1));
        Throws<ArgumentOutOfRangeException>(() => ic.CopyTo(objects, 2));
        Throws<ArgumentException>(() => ic.CopyTo(new object[2, 2], 0));
        Throws<ArgumentException>(() => ic.CopyTo(new string[2], 0));
        var empty = new GeneralTransform3DCollection(); empty.CopyTo([], 0); ((ICollection)empty).CopyTo(Array.Empty<string>(), 0);
        list.Remove(b); Require(c.Count == 1);
        var reentrant = new GeneralTransform3DCollection(); reentrant.Changed += (_, _) => { if(reentrant.Count == 1) reentrant.Add(b); };
        Require(((IList)reentrant).Add(a) == 0 && reentrant.Count == 2);
    }

    [Test]
    public void Enumerators()
    {
        var c = new GeneralTransform3DCollection(); var e = c.GetEnumerator();
        Throws<InvalidOperationException>(() => _ = e.Current); Require(!e.MoveNext() && !e.MoveNext());
        Throws<InvalidOperationException>(() => _ = e.Current); e.Reset(); ((IDisposable)e).Dispose();
        var a = Child(); c.Add(a); e = c.GetEnumerator(); Require(e.MoveNext() && ReferenceEquals(e.Current, a));
        c[0] = Child(); Require(ReferenceEquals(e.Current, a));
        Throws<InvalidOperationException>(() => e.MoveNext()); Throws<InvalidOperationException>(() => e.Reset());
        e = c.GetEnumerator(); e.Reset(); Require(e.MoveNext() && !e.MoveNext());
        Throws<InvalidOperationException>(() => _ = e.Current);
        IEnumerator raw = ((IEnumerable)c).GetEnumerator(); Throws<InvalidOperationException>(() => _ = raw.Current);
        Require(raw.MoveNext() && ReferenceEquals(raw.Current, c[0])); raw.Reset();
        using var generic = ((IEnumerable<GeneralTransform3D>)c).GetEnumerator(); Require(generic.MoveNext());
        var uninitialized = default(GeneralTransform3DCollection.Enumerator); Require(uninitialized.Current is null);
        Throws<NullReferenceException>(() => uninitialized.MoveNext()); Throws<NullReferenceException>(() => uninitialized.Reset());
    }

    [Test]
    public void CloneFreezeAndThreads()
    {
        var child = Child(); var c = new GeneralTransform3DCollection(new[] { child, child });
        var clones = new[] { c.Clone(), c.CloneCurrentValue(), (GeneralTransform3DCollection)c.GetAsFrozen(), (GeneralTransform3DCollection)c.GetCurrentValueAsFrozen() };
        foreach(var clone in clones)
        {
            Require(clone.Count == 2 && !ReferenceEquals(clone[0], child) && !ReferenceEquals(clone[0], clone[1]));
            Require(((TranslateTransform3D)clone[0]).OffsetX == 1);
        }
        Require(!clones[0].IsFrozen && !clones[1].IsFrozen && clones[2].IsFrozen && clones[3].IsFrozen);
        child.Freeze();
        foreach (var frozenChildren in new[] { (GeneralTransform3DCollection)c.GetAsFrozen(), (GeneralTransform3DCollection)c.GetCurrentValueAsFrozen() })
            Require(ReferenceEquals(frozenChildren[0], child) && ReferenceEquals(frozenChildren[1], child));
        foreach (var mutableChildren in new[] { c.Clone(), c.CloneCurrentValue() })
            Require(!mutableChildren[0].IsFrozen && !ReferenceEquals(mutableChildren[0], child) && !ReferenceEquals(mutableChildren[0], mutableChildren[1]));
        c.Freeze(); Require(c.IsFrozen && child.IsFrozen && c.CanFreeze);
        IList list = c; Require(list.IsReadOnly && list.IsFixedSize && ((ICollection)c).IsSynchronized);
        Throws<InvalidOperationException>(() => c.Add(Child())); Throws<InvalidOperationException>(() => c.Clear());
        Throws<ArgumentException>(() => c.Add(null!)); Throws<ArgumentException>(() => c.Insert(0, null!));
        Throws<InvalidOperationException>(() => list.Remove("wrong"));
        var mutable = new GeneralTransform3DCollection(new[] { Child() }); var iterator = mutable.GetEnumerator(); iterator.MoveNext();
        Exception? failure = null;
        var thread = new Thread(() => {
            try {
                Throws<InvalidOperationException>(() => _ = mutable.Count);
                Throws<InvalidOperationException>(() => _ = ((ICollection)mutable).SyncRoot);
                Throws<InvalidOperationException>(() => _ = ((ICollection<GeneralTransform3D>)mutable).IsReadOnly);
                Throws<InvalidOperationException>(() => _ = ((IList)mutable).IsFixedSize);
                Throws<InvalidOperationException>(() => _ = ((ICollection)mutable).IsSynchronized);
                Throws<InvalidOperationException>(() => ((IList)mutable).Contains("wrong"));
                Throws<InvalidOperationException>(() => ((IList)mutable).IndexOf("wrong"));
                Throws<InvalidOperationException>(() => iterator.MoveNext());
                Require(iterator.Current is not null && c.Count == 2);
            } catch(Exception ex) { failure = ex; }
        }); thread.Start(); thread.Join(); if(failure is not null) throw failure;
    }

    [Test]
    public void ReferenceCompiledCaller() => Require(GeneralTransform3DCollectionReferenceCalls.Run().Contains("\"independent\":true"));

    [Test]
    public void ChildCloneModesAndFreezeRefusal()
    {
        var child = new Probe(); var c = new GeneralTransform3DCollection(new GeneralTransform3D[] { child });
        Require(((Probe)c.Clone()[0]).Mode == 1);
        Require(((Probe)c.CloneCurrentValue()[0]).Mode == 2);
        Require(((Probe)((GeneralTransform3DCollection)c.GetAsFrozen())[0]).Mode == 3);
        Require(((Probe)((GeneralTransform3DCollection)c.GetCurrentValueAsFrozen())[0]).Mode == 4);
        var blocked = new GeneralTransform3DCollection(new GeneralTransform3D[] { new Probe { Blocked = true } });
        Require(!blocked.CanFreeze); Throws<InvalidOperationException>(() => blocked.Freeze());
        Require(!blocked.IsFrozen);
        var otherThreadChild = default(Probe);
        var thread = new Thread(() => otherThreadChild = new Probe()); thread.Start(); thread.Join();
        Throws<InvalidOperationException>(() => c.Add(otherThreadChild!));
    }

    [Test]
    public void CollectionItemAcyclicGraphsPreserveIndependentItemsAndInternalAliases()
    {
        var leaf = new GraphProbe();
        var child = new GraphProbe { Left = leaf, Right = leaf };
        var source = new GeneralTransform3DCollection(new GeneralTransform3D[] { child, child });
        for (var mode = 1; mode <= 4; mode++)
        {
            var copy = (GeneralTransform3DCollection)Copy(source, mode);
            var first = (GraphProbe)copy[0]; var second = (GraphProbe)copy[1];
            Require(!ReferenceEquals(first, second) && !ReferenceEquals(first, child));
            Require(ReferenceEquals(first.Left, first.Right) && ReferenceEquals(second.Left, second.Right));
            Require(!ReferenceEquals(first.Left, second.Left) && !ReferenceEquals(first.Left, leaf));
            Require(copy.IsFrozen == (mode >= 3) && first.IsFrozen == (mode >= 3));
            Require(first.Left!.IsFrozen == (mode >= 3) && second.Left!.IsFrozen == (mode >= 3));
        }
        Require(!source.IsFrozen && !child.IsFrozen && !leaf.IsFrozen);
    }

    [Test]
    public void MutableCollectionItemGraphsPreserveRpfCyclicBackReferences()
    {
        var leaf = new GraphProbe();
        var child = new GraphProbe { Left = leaf, Right = leaf };
        var source = new GeneralTransform3DCollection(new GeneralTransform3D[] { child, child });
        child.Parent = source;
        leaf.Parent = child;
        for (var mode = 1; mode <= 2; mode++)
        {
            var copy = (GeneralTransform3DCollection)Copy(source, mode);
            var first = (GraphProbe)copy[0]; var second = (GraphProbe)copy[1];
            Require(!ReferenceEquals(first, second) && !ReferenceEquals(first, child));
            Require(ReferenceEquals(first.Left, first.Right) && ReferenceEquals(second.Left, second.Right));
            Require(!ReferenceEquals(first.Left, second.Left) && !ReferenceEquals(first.Left, leaf));
            Require(ReferenceEquals(first.Parent, copy) && ReferenceEquals(second.Parent, copy));
            Require(ReferenceEquals(((GraphProbe)first.Left!).Parent, first));
            Require(ReferenceEquals(((GraphProbe)second.Left!).Parent, second));
            Require(!copy.IsFrozen && !first.IsFrozen && !second.IsFrozen && !first.Left!.IsFrozen && !second.Left!.IsFrozen);
        }
        Require(!source.IsFrozen && !child.IsFrozen && !leaf.IsFrozen);
    }

    [Test]
    public void FrozenCollectionItemGraphsRejectCyclesUnderRpfBoundedFreezeBehavior()
    {
        var leaf = new GraphProbe();
        var child = new GraphProbe { Left = leaf, Right = leaf };
        var source = new GeneralTransform3DCollection(new GeneralTransform3D[] { child, child });
        child.Parent = source;
        leaf.Parent = child;
        // RPF's bounded FreezeSession deliberately rejects active-node cycles.
        for (var mode = 3; mode <= 4; mode++)
        {
            Throws<InvalidOperationException>(() => Copy(source, mode));
            Require(!source.IsFrozen && !child.IsFrozen && !leaf.IsFrozen);
            Require(source.Count == 2 && ReferenceEquals(source[0], child) && ReferenceEquals(source[1], child));
            Require(ReferenceEquals(child.Left, leaf) && ReferenceEquals(child.Right, leaf));
            Require(ReferenceEquals(child.Parent, source) && ReferenceEquals(leaf.Parent, child));
            // A rejected frozen copy leaves the source usable for mutable cloning.
            var copy = source.Clone();
            Require(ReferenceEquals(((GraphProbe)copy[0]).Parent, copy));
        }
        leaf.Parent = null;
        child.Parent = null;
        Require(((GeneralTransform3DCollection)source.GetAsFrozen()).IsFrozen);
        Require(((GeneralTransform3DCollection)source.GetCurrentValueAsFrozen()).IsFrozen);
    }

    [Test]
    public void CollectionItemCloneFailuresRestoreTheOuterSession()
    {
        for (var mode = 1; mode <= 4; mode++)
        {
            var failing = new GraphProbe { ThrowMode = mode };
            var failures = new GeneralTransform3DCollection(new GeneralTransform3D[] { failing });
            Throws<InvalidOperationException>(() => Copy(failures, mode));
            var leaf = new GraphProbe();
            var child = new GraphProbe { Left = leaf, Right = leaf, FailureCollection = failures };
            var source = new GeneralTransform3DCollection(new GeneralTransform3D[] { child, child });
            var copy = (GeneralTransform3DCollection)Copy(source, mode);
            Require(((GraphProbe)copy[0]).RecoveredAlias && ((GraphProbe)copy[1]).RecoveredAlias);
            Require(!ReferenceEquals(copy[0], copy[1]));
            failing.ThrowMode = 0;
            failing.Left = new GraphProbe();
            Require(((GeneralTransform3DCollection)Copy(failures, mode)).Count == 1);
        }
    }

    [Test]
    public void DirectCollectionCoreHooksCloneEachItem()
    {
        var child = Child();
        var source = new GeneralTransform3DCollection(new[] { child, child });
        var names = new[] { "CloneCore", "CloneCurrentValueCore", "GetAsFrozenCore", "GetCurrentValueAsFrozenCore" };
        for (var index = 0; index < names.Length; index++)
        {
            var target = new GeneralTransform3DCollection();
            typeof(GeneralTransform3DCollection).GetMethod(names[index], BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(target, new object[] { source });
            Require(target.Count == 2 && !ReferenceEquals(target[0], child) && !ReferenceEquals(target[0], target[1]));
            Require(target[0].IsFrozen == (index >= 2));
        }
    }

    [Test]
    public void DetachedMutableCollectionIsNotSynchronized()
    {
        var source = new GeneralTransform3DCollection();
        typeof(System.Windows.Threading.DispatcherObject).GetMethod("DetachFromDispatcher", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(source, null);
        Require(source.Dispatcher is null && !source.IsFrozen && !((ICollection)source).IsSynchronized);
        Exception? failure = null;
        var thread = new Thread(() => {
            try { Require(source.Count == 0 && !((ICollection)source).IsSynchronized); }
            catch (Exception exception) { failure = exception; }
        });
        thread.Start(); thread.Join(); if (failure is not null) throw failure;
    }

    static Freezable Copy(Freezable source, int mode) => mode switch
    {
        1 => source.Clone(),
        2 => source.CloneCurrentValue(),
        3 => source.GetAsFrozen(),
        _ => source.GetCurrentValueAsFrozen(),
    };

    sealed class GraphProbe : GeneralTransform3D
    {
        static readonly DependencyProperty LeftProperty = DependencyProperty.Register("Left", typeof(Freezable), typeof(GraphProbe));
        static readonly DependencyProperty RightProperty = DependencyProperty.Register("Right", typeof(Freezable), typeof(GraphProbe));
        static readonly DependencyProperty ParentProperty = DependencyProperty.Register("Parent", typeof(Freezable), typeof(GraphProbe));
        public Freezable? Left { get => (Freezable?)GetValue(LeftProperty); set => SetValue(LeftProperty, value); }
        public Freezable? Right { get => (Freezable?)GetValue(RightProperty); set => SetValue(RightProperty, value); }
        public Freezable? Parent { get => (Freezable?)GetValue(ParentProperty); set => SetValue(ParentProperty, value); }
        public int ThrowMode { get; set; }
        public GeneralTransform3DCollection? FailureCollection { get; set; }
        public bool RecoveredAlias { get; private set; }
        public override GeneralTransform3D? Inverse => this;
        public override bool TryTransform(Point3D point, out Point3D result) { result = point; return true; }
        public override Rect3D TransformBounds(Rect3D rect) => rect;
        protected override Freezable CreateInstanceCore() => new GraphProbe();
        protected override void CloneCore(Freezable source) { base.CloneCore(source); Complete((GraphProbe)source, 1); }
        protected override void CloneCurrentValueCore(Freezable source) { base.CloneCurrentValueCore(source); Complete((GraphProbe)source, 2); }
        protected override void GetAsFrozenCore(Freezable source) { base.GetAsFrozenCore(source); Complete((GraphProbe)source, 3); }
        protected override void GetCurrentValueAsFrozenCore(Freezable source) { base.GetCurrentValueAsFrozenCore(source); Complete((GraphProbe)source, 4); }
        void Complete(GraphProbe source, int mode)
        {
            if (source.ThrowMode == mode) throw new InvalidOperationException("Deliberate clone failure.");
            if (source.FailureCollection is { } failures)
            {
                Throws<InvalidOperationException>(() => Copy(failures, mode));
                RecoveredAlias = ReferenceEquals(Left, Copy(source.Left!, mode));
            }
        }
    }

    sealed class Probe : GeneralTransform3D
    {
        public int Mode { get; private set; }
        public bool Blocked { get; set; }
        public override GeneralTransform3D? Inverse => this;
        public override bool TryTransform(Point3D inPoint, out Point3D result) { result = inPoint; return true; }
        public override Rect3D TransformBounds(Rect3D rect) => rect;
        protected override System.Windows.Freezable CreateInstanceCore() => new Probe();
        protected override bool FreezeCore(bool isChecking) => !Blocked && base.FreezeCore(isChecking);
        protected override void CloneCore(System.Windows.Freezable sourceFreezable) { base.CloneCore(sourceFreezable); Mode = 1; }
        protected override void CloneCurrentValueCore(System.Windows.Freezable sourceFreezable) { base.CloneCurrentValueCore(sourceFreezable); Mode = 2; }
        protected override void GetAsFrozenCore(System.Windows.Freezable sourceFreezable) { base.GetAsFrozenCore(sourceFreezable); Mode = 3; }
        protected override void GetCurrentValueAsFrozenCore(System.Windows.Freezable sourceFreezable) { base.GetCurrentValueAsFrozenCore(sourceFreezable); Mode = 4; }
    }
}
