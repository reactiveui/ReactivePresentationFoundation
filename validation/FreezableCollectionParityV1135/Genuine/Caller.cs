using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows;

public static class Caller
{
    public static void Verify()
    {
        var first = new Child();
        var second = new Child();
        var collection = new FreezableCollection<Child>(2);
        var log = new List<string>();
        collection.Changed += (_, _) => log.Add("Changed");
        ((INotifyPropertyChanged)collection).PropertyChanged += (_, e) => log.Add(e.PropertyName!);
        ((INotifyCollectionChanged)collection).CollectionChanged += (_, e) => log.Add(e.Action.ToString());
        if (((IList)collection).Add(first) != 1) throw new Exception("Historical IList.Add result");
        if (string.Join(",", log) != "Changed,Count,Item[],Add") throw new Exception("Notification order");
        collection.Insert(0, second);
        collection[1] = second;
        if (collection.Count != 2 || !collection.Contains(second) || collection.IndexOf(second) != 0) throw new Exception("Membership");
        var iterator = collection.GetEnumerator();
        if (!iterator.MoveNext() || iterator.Current != second) throw new Exception("Enumerator");
        iterator.Reset();
        ((IDisposable)iterator).Dispose();
        if (collection.Clone().Count != 2 || collection.CloneCurrentValue().Count != 2) throw new Exception("Clones");
        var frozen = (FreezableCollection<Child>)collection.GetAsFrozen();
        if (!frozen.IsFrozen || !frozen[0].IsFrozen) throw new Exception("Frozen graph");
        var ordinary = new DependencyObject();
        var objects = new FreezableCollection<DependencyObject>(new[] { ordinary });
        if (!ReferenceEquals(objects.Clone()[0], ordinary) || objects.CanFreeze) throw new Exception("Ordinary dependency object semantics");
        collection.RemoveAt(0);
        if (!collection.Remove(second)) throw new Exception("Remove");
        collection.Clear();
    }

    private sealed class Child : Freezable
    {
        protected override Freezable CreateInstanceCore() => new Child();
    }
}
