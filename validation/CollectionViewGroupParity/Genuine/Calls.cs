using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Data;

public static class Calls
{
    public static string[] Run()
    {
        var rows = new List<string>();
        var map = typeof(CollectionViewGroup).GetInterfaceMap(typeof(INotifyPropertyChanged));
        for (int index = 0; index < map.InterfaceMethods.Length; index++) rows.Add("interface:" + map.InterfaceMethods[index].Name + "=" + map.TargetMethods[index].Name + "/" + map.TargetMethods[index].Attributes);
        void Observe(string key, Action action)
        {
            try { action(); rows.Add(key + "=ok"); }
            catch (Exception ex) { rows.Add(key + "=!" + ex.GetType().FullName + ":" + (ex is ArgumentException a ? a.ParamName : "") + ":" + ex.Message); }
        }
        foreach (object? name in new object?[] { null, "", "group", 42, new HostileName() })
        {
            var value = new Probe(name!, rows);
            rows.Add($"initial={ReferenceEquals(value.Name, name)}/{value.ItemCount}/{value.CountValue}/{value.Items.Count}/{value.IsBottomLevel}/{ReferenceEquals(value.Items, value.Items)}/{ReferenceEquals(value.Mutable, value.Mutable)}/{ReferenceEquals(value.Mutable, value.Items)}");
            Observe("null-no-handler", () => value.Notify(null!));
            foreach (int count in new[] { 0, 1, 1, -1, int.MinValue, int.MaxValue, 0 })
            { Observe("count-unsubscribed:" + count, () => value.CountValue = count); rows.Add("count=" + value.ItemCount); }
        }
        var group = new Probe("events", rows);
        PropertyChangedEventArgs? sent = null;
        PropertyChangedEventHandler handler = (sender, e) => rows.Add($"property={ReferenceEquals(sender, group)}/{e?.PropertyName ?? "<null>"}/{ReferenceEquals(e, sent)}/{group.ItemCount}/{group.Items.Count}");
        ((INotifyPropertyChanged)group).PropertyChanged += null;
        ((INotifyPropertyChanged)group).PropertyChanged -= null;
        group.Attach(null!); group.Detach(null!);
        ((INotifyPropertyChanged)group).PropertyChanged += handler;
        group.Attach(handler);
        foreach (int count in new[] { 0, 2, 2, -5, int.MinValue, int.MaxValue, 0 }) Observe("count-subscribed:" + count, () => group.CountValue = count);
        foreach (string? name in new string?[] { null, "", "Name", "ItemCount", "custom" })
        { sent = new PropertyChangedEventArgs(name); Observe("notify:" + (name ?? "<null>"), () => group.Notify(sent)); }
        Observe("null-subscribed", () => group.Notify(null!));
        group.Detach(handler);
        Observe("single", () => group.CountValue = 7);
        ((INotifyPropertyChanged)group).PropertyChanged -= handler;
        Observe("removed", () => group.CountValue = 8);
        ((INotifyPropertyChanged)group).PropertyChanged -= handler;
        var list = (INotifyCollectionChanged)group.Items;
        list.CollectionChanged += (sender, e) => rows.Add($"collection={ReferenceEquals(sender, group.Items)}/{e.Action}/{e.NewStartingIndex}/{e.OldStartingIndex}/{e.NewItems?.Count ?? -1}/{e.OldItems?.Count ?? -1}/{group.Items.Count}/{group.ItemCount}");
        ((INotifyPropertyChanged)group.Items).PropertyChanged += (sender, e) => rows.Add($"items-property={ReferenceEquals(sender, group.Items)}/{e.PropertyName}/{group.Items.Count}");
        var identity = new object();
        group.Mutable.Add(identity); rows.Add("identity=" + ReferenceEquals(group.Items[0], identity));
        group.Mutable.Add(null!); group.Mutable.Insert(0, "front"); group.Mutable[1] = "replace"; group.Mutable.Move(0, 2); group.Mutable.RemoveAt(0); group.Mutable.Clear(); group.Mutable.Clear();
        Observe("readonly-add", () => ((IList)group.Items).Add("bad"));
        Observe("readonly-set", () => ((IList)group.Items)[0] = "bad");
        rows.Add($"readonly={((IList)group.Items).IsReadOnly}/{((IList)group.Items).IsFixedSize}/{group.ItemCount}/{group.Items.Count}");
        var reentrant = new Probe(null!, rows);
        bool inside = false;
        PropertyChangedEventHandler nested = (_, e) => { rows.Add("nested:" + e.PropertyName + ":" + reentrant.ItemCount); if (!inside) { inside = true; reentrant.CountValue = -2; inside = false; } };
        ((INotifyPropertyChanged)reentrant).PropertyChanged += nested;
        reentrant.CountValue = 5;
        ((INotifyPropertyChanged)reentrant).PropertyChanged -= nested;
        var collectionReentrant = new Probe("collection-reentrant", rows);
        bool once = false;
        NotifyCollectionChangedEventHandler mutate = (_, _) => { if (!once) { once = true; collectionReentrant.Mutable.Add("nested"); } };
        ((INotifyCollectionChanged)collectionReentrant.Items).CollectionChanged += mutate;
        Observe("collection-reentrant-one", () => collectionReentrant.Mutable.Add("outer"));
        rows.Add("collection-reentrant-state=" + string.Join(",", collectionReentrant.Items));
        var throwing = new Probe("throw", rows);
        PropertyChangedEventHandler throws = (_, _) => throw new InvalidOperationException("handler");
        ((INotifyPropertyChanged)throwing).PropertyChanged += throws;
        Observe("throw-notify", () => throwing.Notify(new("x")));
        Observe("throw-count", () => throwing.CountValue = 10);
        rows.Add("after-throw=" + throwing.ItemCount);
        ((INotifyPropertyChanged)throwing).PropertyChanged -= throws;
        Observe("after-remove", () => throwing.CountValue = 11);
        var routed = new Routed(rows);
        ((INotifyPropertyChanged)routed).PropertyChanged += handler;
        ((INotifyPropertyChanged)routed).PropertyChanged -= handler;
        routed.Attach(handler); routed.Detach(handler);
        routed.CountValue = 3; routed.Notify(new("custom"));
        return rows.ToArray();
    }
    private sealed class HostileName
    {
        public override string ToString() => throw new InvalidOperationException("name must retain identity");
        public override bool Equals(object? obj) => throw new InvalidOperationException("name equality");
        public override int GetHashCode() => throw new InvalidOperationException("name hashing");
    }
    private class Probe(object name, List<string> rows) : CollectionViewGroup(name)
    {
        public override bool IsBottomLevel => true;
        public int CountValue { get => ProtectedItemCount; set => ProtectedItemCount = value; }
        public ObservableCollection<object> Mutable => ProtectedItems;
        public void Notify(PropertyChangedEventArgs e) => OnPropertyChanged(e);
        public void Attach(PropertyChangedEventHandler handler) => PropertyChanged += handler;
        public void Detach(PropertyChangedEventHandler handler) => PropertyChanged -= handler;
        protected override void OnPropertyChanged(PropertyChangedEventArgs e) { rows.Add("override:" + (e?.PropertyName ?? "<null>")); base.OnPropertyChanged(e!); }
    }
    private sealed class Routed : Probe
    {
        private readonly List<string> _rows;
        public Routed(List<string> rows) : base("routed", rows) { _rows = rows; }
        protected override event PropertyChangedEventHandler PropertyChanged
        {
            add { _rows.Add("virtual-add"); base.PropertyChanged += value; }
            remove { _rows.Add("virtual-remove"); base.PropertyChanged -= value; }
        }
    }
}
