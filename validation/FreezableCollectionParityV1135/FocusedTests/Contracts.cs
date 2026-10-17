using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows;
using PropertyMetadata = System.Windows.PropertyMetadata;

public sealed class Contracts
{
    [Test]
    public void GenuineReferenceCaller() => Caller.Verify();

    [Test]
    public void MembershipInterfacesAndNotificationOrder()
    {
        var a = new Child(); var b = new Child();
        var c = new FreezableCollection<Child>();
        var list = (IList)c; var generic = (ICollection<Child>)c; var arrayCollection = (ICollection)c;
        Check(!list.IsReadOnly && !list.IsFixedSize && !generic.IsReadOnly && arrayCollection.IsSynchronized && ReferenceEquals(arrayCollection.SyncRoot, c));
        var log = new List<string>();
        EventHandler changed = (_, _) => log.Add("changed");
        PropertyChangedEventHandler property = (_, e) => log.Add(e.PropertyName!);
        NotifyCollectionChangedEventHandler collection = (_, e) => log.Add($"{e.Action}:{e.OldStartingIndex}:{e.NewStartingIndex}");
        c.Changed += changed;
        ((INotifyPropertyChanged)c).PropertyChanged += property;
        ((INotifyCollectionChanged)c).CollectionChanged += collection;
        Check(list.Add(a) == 1);
        Equal("changed,Count,Item[],Add:-1:0", string.Join(',', log)); log.Clear();
        list[0] = b;
        Equal("changed,Item[],Replace:0:0", string.Join(',', log)); log.Clear();
        c[0] = b;
        Equal("changed", string.Join(',', log)); log.Clear();
        list.Insert(0, a);
        Check(c.Contains(a) && list.Contains(a) && c.IndexOf(b) == 1 && list.IndexOf(b) == 1 && ReferenceEquals(list[1], b));
        Check(!list.Contains("wrong") && list.IndexOf("wrong") == -1);
        list.Remove("wrong"); Check(!c.Remove(new Child()));
        list.Remove(a); c.RemoveAt(0); c.Clear();
        Check(log.Contains("Remove:0:-1") && log.Contains("Reset:-1:-1"));
        c.Changed -= changed;
        ((INotifyPropertyChanged)c).PropertyChanged -= property;
        ((INotifyCollectionChanged)c).CollectionChanged -= collection;
        c.Add(a); c.Clear();
        c.Freeze();
        Check(list.IsReadOnly && list.IsFixedSize && generic.IsReadOnly && arrayCollection.IsSynchronized);
    }

    [Test]
    public void ConstructorPathsAndPartialFailures()
    {
        var a = new Child();
        Check(new FreezableCollection<Child>(new[] { a }).Count == 1);
        Check(new FreezableCollection<Child>(new GenericOnly(a)).Count == 1);
        Check(new FreezableCollection<Child>(Yield(a)).Count == 1);
        Check(new FreezableCollection<Child>(Array.Empty<Child>()).Count == 0);
        Throws<ArgumentNullException>(() => _ = new FreezableCollection<Child>(null!));
        Throws<ArgumentOutOfRangeException>(() => _ = new FreezableCollection<Child>(-1));
        Throws<ArgumentException>(() => _ = new FreezableCollection<Child>(new[] { a, null! }));
        Throws<ApplicationException>(() => _ = new FreezableCollection<Child>(FailAfter(a)));
    }

    [Test]
    public void NullTypeIndexAndFrozenPrecedence()
    {
        var c = new FreezableCollection<Child>(); var list = (IList)c;
        Throws<ArgumentException>(() => c.Add(null!));
        Throws<ArgumentException>(() => c.Insert(-1, null!));
        Throws<ArgumentException>(() => c[-1] = null!);
        Throws<ArgumentNullException>(() => list.Add(null));
        Throws<ArgumentException>(() => list.Add("wrong"));
        Throws<ArgumentException>(() => list.Insert(-1, "wrong"));
        Throws<ArgumentNullException>(() => list[-1] = null);
        Throws<ArgumentOutOfRangeException>(() => _ = c[-1]);
        Throws<ArgumentOutOfRangeException>(() => c[-1] = new Child());
        Throws<ArgumentOutOfRangeException>(() => c.RemoveAt(-1));
        Throws<ArgumentOutOfRangeException>(() => c.Insert(-1, new Child()));
        c.Freeze();
        Throws<ArgumentException>(() => c.Add(null!));
        Throws<ArgumentException>(() => c.Insert(0, null!));
        Throws<ArgumentOutOfRangeException>(() => c.RemoveAt(0));
        Throws<InvalidOperationException>(() => c.Add(new Child()));
        Throws<InvalidOperationException>(() => c.Remove(null!));
        Throws<InvalidOperationException>(() => list.Remove("wrong"));
        Throws<InvalidOperationException>(c.Clear);
    }

    [Test]
    public void CopyToVariantsAndBounds()
    {
        var a = new Child(); var c = new FreezableCollection<Child>(new[] { a });
        var typed = new Child[2]; c.CopyTo(typed, 1); Check(ReferenceEquals(typed[1], a));
        var objects = new object[2]; ((ICollection)c).CopyTo(objects, 1); Check(ReferenceEquals(objects[1], a));
        Throws<ArgumentNullException>(() => c.CopyTo(null!, 0));
        Throws<ArgumentOutOfRangeException>(() => c.CopyTo(typed, -1));
        Throws<ArgumentOutOfRangeException>(() => c.CopyTo(typed, 2));
        Throws<ArgumentNullException>(() => ((ICollection)c).CopyTo(null!, 0));
        Throws<ArgumentOutOfRangeException>(() => ((ICollection)c).CopyTo(objects, -1));
        Throws<ArgumentOutOfRangeException>(() => ((ICollection)c).CopyTo(objects, 2));
        Throws<ArgumentException>(() => ((ICollection)c).CopyTo(new object[2, 2], 0));
        Throws<ArgumentException>(() => ((ICollection)c).CopyTo(new string[2], 0));
        var bounded = Array.CreateInstance(typeof(Child), new[] { 3 }, new[] { 1 });
        ((ICollection)c).CopyTo(bounded, 1); Check(ReferenceEquals(bounded.GetValue(1), a));
        var empty = new FreezableCollection<Child>();
        empty.CopyTo(Array.Empty<Child>(), 0); ((ICollection)empty).CopyTo(Array.Empty<object>(), 0);
    }

    [Test]
    public void EnumeratorStatesVersionsAndCachedCurrent()
    {
        var a = new Child(); var c = new FreezableCollection<Child>(new[] { a });
        var e = c.GetEnumerator();
        Throws<InvalidOperationException>(() => _ = e.Current);
        Check(e.MoveNext() && ReferenceEquals(e.Current, a));
        Check(ReferenceEquals(((IEnumerator)e).Current, a));
        c[0] = a;
        Check(ReferenceEquals(e.Current, a));
        Throws<InvalidOperationException>(() => e.MoveNext());
        Throws<InvalidOperationException>(e.Reset);
        e = c.GetEnumerator(); e.Reset(); Check(e.MoveNext()); Check(!e.MoveNext() && !e.MoveNext());
        Throws<InvalidOperationException>(() => _ = e.Current);
        e.Reset(); Check(e.MoveNext()); ((IDisposable)e).Dispose();
        using var generic = ((IEnumerable<Child>)c).GetEnumerator(); Check(generic.MoveNext());
        var nonGeneric = ((IEnumerable)c).GetEnumerator(); Check(nonGeneric.MoveNext());
        c.Clear(); var empty = c.GetEnumerator(); Check(!empty.MoveNext());
        var uninitialized = default(FreezableCollection<Child>.Enumerator); Check(uninitialized.Current is null);
        Throws<NullReferenceException>(() => uninitialized.MoveNext());
    }

    [Test]
    public void ChildOwnershipDuplicatesAndDetach()
    {
        var child = new Child(); var c = new FreezableCollection<Child>(new[] { child, child });
        var notifications = 0; c.Changed += (_, _) => notifications++;
        child.Touch(); Check(notifications == 1);
        c.RemoveAt(0); notifications = 0; child.Touch(); Check(notifications == 1);
        c.Clear(); notifications = 0; child.Touch(); Check(notifications == 0);
        c.Add(child); c[0] = new Child(); notifications = 0; child.Touch(); Check(notifications == 0);
    }

    [Test]
    public void CloneModesAndOrdinaryChildren()
    {
        var child = new Child { Value = 4 }; var c = new FreezableCollection<Child>(new[] { child, child });
        foreach (var clone in new[] { c.Clone(), c.CloneCurrentValue(), (FreezableCollection<Child>)c.GetAsFrozen(), (FreezableCollection<Child>)c.GetCurrentValueAsFrozen() })
        {
            Check(clone.Count == 2 && clone[0].Value == 4 && !ReferenceEquals(clone[0], child) && !ReferenceEquals(clone[0], clone[1]));
        }
        child.Freeze();
        var frozenCopy = (FreezableCollection<Child>)c.GetAsFrozen();
        Check(ReferenceEquals(frozenCopy[0], child) && ReferenceEquals(frozenCopy[1], child));
        Check(!ReferenceEquals(c.Clone()[0], child));
        c.Freeze(); Check(c.IsFrozen && ReferenceEquals(c.GetAsFrozen(), c));
        var ordinary = new DependencyObject(); var objects = new FreezableCollection<DependencyObject>(new[] { ordinary });
        Check(ReferenceEquals(objects.Clone()[0], ordinary) && ReferenceEquals(objects.CloneCurrentValue()[0], ordinary));
        Check(!objects.CanFreeze); Throws<InvalidOperationException>(objects.Freeze);
        Throws<InvalidOperationException>(() => objects.GetAsFrozen());
        Throws<InvalidOperationException>(() => objects.GetCurrentValueAsFrozen());
        var refusing = new FreezableCollection<Child>(new[] { new Child { RefuseFreeze = true } });
        Check(!refusing.CanFreeze); Throws<InvalidOperationException>(refusing.Freeze);
        var wrong = new FreezableCollection<WrongClone>(new[] { new WrongClone() });
        Throws<InvalidOperationException>(() => wrong.Clone());
    }

    [Test]
    public void ReentrancySingleAndMultipleListenersAndRecovery()
    {
        foreach (var multiple in new[] { false, true })
        {
            var c = new FreezableCollection<Child>(); var child = new Child();
            NotifyCollectionChangedEventHandler handler = (_, _) =>
            {
                Throws<InvalidOperationException>(() => c.Add(null!));
                Throws<InvalidOperationException>(() => c.Insert(0, child));
                Throws<InvalidOperationException>(() => c[0] = child);
                Throws<InvalidOperationException>(() => c.Remove(child));
                Throws<InvalidOperationException>(() => c.RemoveAt(0));
                Throws<InvalidOperationException>(c.Clear);
                Check(!c.Remove(new Child()));
            };
            ((INotifyCollectionChanged)c).CollectionChanged += handler;
            if (multiple) ((INotifyCollectionChanged)c).CollectionChanged += (_, _) => { };
            c.Add(child);
            ((INotifyCollectionChanged)c).CollectionChanged -= handler;
            c.Clear();
        }
        var properties = new FreezableCollection<Child>();
        PropertyChangedEventHandler reentrant = (_, _) => Throws<InvalidOperationException>(properties.Clear);
        ((INotifyPropertyChanged)properties).PropertyChanged += reentrant;
        properties.Add(new Child());
        ((INotifyPropertyChanged)properties).PropertyChanged -= reentrant;
        NotifyCollectionChangedEventHandler throwing = (_, _) => throw new ApplicationException();
        ((INotifyCollectionChanged)properties).CollectionChanged += throwing;
        Throws<ApplicationException>(() => properties.Add(new Child()));
        ((INotifyCollectionChanged)properties).CollectionChanged -= throwing;
        properties.Clear();
        PropertyChangedEventHandler propertyThrowing = (_, _) => throw new ApplicationException();
        ((INotifyPropertyChanged)properties).PropertyChanged += propertyThrowing;
        Throws<ApplicationException>(() => properties.Add(new Child()));
        ((INotifyPropertyChanged)properties).PropertyChanged -= propertyThrowing;
        properties.Clear();
    }

    [Test]
    public void ThreadAccessAndFrozenPublication()
    {
        var c = new FreezableCollection<Child>(new[] { new Child() });
        var iterator = c.GetEnumerator(); iterator.MoveNext();
        OnThread(() =>
        {
            Throws<InvalidOperationException>(() => _ = c.Count);
            Throws<InvalidOperationException>(() => c.Add(new Child()));
            Throws<InvalidOperationException>(() => ((IList)c).Contains("wrong"));
            Throws<InvalidOperationException>(() => ((IList)c).IndexOf("wrong"));
            Throws<InvalidOperationException>(() => _ = ((IList)c).IsReadOnly);
            Throws<InvalidOperationException>(() => _ = ((ICollection)c).SyncRoot);
            Throws<InvalidOperationException>(() => _ = ((ICollection)c).IsSynchronized);
            Throws<InvalidOperationException>(() => iterator.MoveNext());
            Check(iterator.Current is not null);
        });
        DependencyObject? foreign = null; OnThread(() => foreign = new DependencyObject());
        Throws<InvalidOperationException>(() => new FreezableCollection<DependencyObject>().Add(foreign!));
        c.Freeze();
        OnThread(() =>
        {
            Check(c.Count == 1 && c[0].IsFrozen && ((ICollection)c).IsSynchronized);
            Check(c.GetEnumerator().MoveNext());
            var copy = new Child[1]; c.CopyTo(copy, 0); Check(ReferenceEquals(copy[0], c[0]));
            Throws<InvalidOperationException>(() => c.Clear());
        });
    }

    private static void OnThread(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() => { try { action(); } catch (Exception e) { failure = e; } });
        thread.Start(); thread.Join(); if (failure is not null) throw new Exception("Worker assertion failed", failure);
    }
    private static IEnumerable<Child> Yield(Child child) { yield return child; }
    private static IEnumerable<Child> FailAfter(Child child) { yield return child; throw new ApplicationException(); }
    private static void Check(bool value) { if (!value) throw new Exception("Contract assertion failed"); }
    private static void Equal(string expected, string actual) { if (expected != actual) throw new Exception($"Expected {expected}, got {actual}"); }
    private static void Throws<T>(Action action) where T : Exception
    {
        try { action(); } catch (Exception e) { if (e.GetType() == typeof(T)) return; throw new Exception($"Expected {typeof(T)}, got {e.GetType()}", e); }
        throw new Exception($"Expected {typeof(T)}");
    }
    private class Child : Freezable
    {
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register("Value", typeof(int), typeof(Child), new PropertyMetadata(0));
        public int Value { get => (int)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
        public bool RefuseFreeze { get; set; }
        public void Touch() { WritePreamble(); WritePostscript(); }
        protected override Freezable CreateInstanceCore() => new Child();
        protected override bool FreezeCore(bool checking) => !RefuseFreeze && base.FreezeCore(checking);
    }
    private sealed class WrongClone : Freezable { protected override Freezable CreateInstanceCore() => new Child(); }
    private sealed class GenericOnly(Child child) : ICollection<Child>
    {
        public int Count => 1;
        public bool IsReadOnly => true;
        public IEnumerator<Child> GetEnumerator() { yield return child; }
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        public void Add(Child item) => throw new NotSupportedException();
        public void Clear() => throw new NotSupportedException();
        public bool Contains(Child item) => ReferenceEquals(item, child);
        public void CopyTo(Child[] array, int arrayIndex) => array[arrayIndex] = child;
        public bool Remove(Child item) => throw new NotSupportedException();
    }
}
