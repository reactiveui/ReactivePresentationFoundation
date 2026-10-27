using System;
using System.Collections;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

static class Program
{
    [STAThread]
    static void Main()
    {
        var local = new ItemsControl();
        Probe("local", local, local.Items);
        Report("local-add", () => local.Items.Add("local"));
        var localRoot = ((ICollection)local.Items).SyncRoot;
        Console.WriteLine($"local-after-add;syncRootType={localRoot.GetType().FullName};syncRootIdentity={ReferenceEquals(localRoot, ((ICollection)local.Items).SyncRoot)}");
        CultureProbe("collection-view", new StatusProbe(Array.Empty<object>()));
        CultureProbe("list-view", new ListCollectionView(new ArrayList()));
        CultureProbe("item-collection", new ItemsControl().Items);
        CultureProbe("active-item-collection", new ItemsControl { ItemsSource = new[] { "currency" } }.Items, true);

        var source = new ObservableCollection<string> { "source" };
        var sourceOwner = new ItemsControl { ItemsSource = source };
        Probe("source", sourceOwner, sourceOwner.Items);
        var explicitOwner = new ItemsControl { ItemsSource = new ListCollectionView(source) };
        Probe("explicit-list-view-source", explicitOwner, explicitOwner.Items);
    }

    static void Probe(string name, ItemsControl owner, ItemCollection items)
    {
        var collection = (ICollection)items;
        var list = (IList)items;
        var syncRoot = Safe(() => collection.SyncRoot);
        Console.WriteLine($"{name};count={items.Count};needsRefresh={items.NeedsRefresh};isSynchronized={collection.IsSynchronized};syncRoot={syncRoot};listReadOnly={list.IsReadOnly};listFixed={list.IsFixedSize};itemProperties={items is IItemProperties props};itemPropertiesNull={(items is IItemProperties propertyView ? propertyView.ItemProperties is null : true)};itemPropertiesCount={(items is IItemProperties itemPropertyView ? itemPropertyView.ItemProperties?.Count ?? -1 : -2)}");
        if (items is ICollectionViewLiveShaping live)
        {
            Console.WriteLine($"{name};canFilter={live.CanChangeLiveFiltering};liveFilter={Safe(() => live.IsLiveFiltering)};filterListIdentity={Safe(() => ReferenceEquals(live.LiveFilteringProperties, live.LiveFilteringProperties))};canSort={live.CanChangeLiveSorting};liveSort={Safe(() => live.IsLiveSorting)};sortListIdentity={Safe(() => ReferenceEquals(live.LiveSortingProperties, live.LiveSortingProperties))};canGroup={live.CanChangeLiveGrouping};liveGroup={Safe(() => live.IsLiveGrouping)};groupListIdentity={Safe(() => ReferenceEquals(live.LiveGroupingProperties, live.LiveGroupingProperties))}");
            var filter = Safe(() => { live.IsLiveFiltering = true; return "ok"; });
            var sort = Safe(() => { live.IsLiveSorting = true; return "ok"; });
            var group = Safe(() => { live.IsLiveGrouping = true; return "ok"; });
            Console.WriteLine($"{name};setLiveFilter={filter}/after={Safe(() => live.IsLiveFiltering)};setLiveSort={sort}/after={Safe(() => live.IsLiveSorting)};setLiveGroup={group}/after={Safe(() => live.IsLiveGrouping)}");
        }
        if (items is IEditableCollectionView editable)
        {
            var addNewItem = items is IEditableCollectionViewAddNewItem addNew ? addNew.CanAddNewItem : false;
            var addNewResult = Safe(() => editable.AddNew());
            Console.WriteLine($"{name};canAddNew={editable.CanAddNew};canAddNewItem={addNewItem};canRemove={editable.CanRemove};AddNew={addNewResult}");
        }
        if (items is IWeakEventListener weak)
            Console.WriteLine($"{name};weakReceive={Safe(() => weak.ReceiveWeakEvent(typeof(object), owner, EventArgs.Empty))}");
    }

    static void CultureProbe(string name, ICollectionView view, bool moveCurrent = false)
    {
                view.Refresh();
        if (moveCurrent) view.MoveCurrentToFirst();
        var changing = 0;
        var changed = 0;
        view.CurrentChanging += (_, _) => changing++;
        view.CurrentChanged += (_, _) => changed++;
        var before = $"{view.CurrentPosition}/{view.CurrentItem ?? "null"}";
        var beforeRefresh = ((CollectionView)view).NeedsRefresh;
        var defaultCulture = view.Culture?.Name ?? "null";
        view.Culture = CultureInfo.GetCultureInfo("fr-FR");
        Console.WriteLine($"culture-{name};default={defaultCulture};after={view.Culture?.Name ?? "null"};needsRefresh={beforeRefresh}->{((CollectionView)view).NeedsRefresh};currency={before}->{view.CurrentPosition}/{view.CurrentItem ?? "null"};changing={changing};changed={changed}");
    }

    static string Safe<T>(Func<T> action)
    {
        try { var value = action(); return value?.ToString() ?? "null"; }
        catch (Exception e) { return $"THREW:{e.GetType().FullName}:{e.Message}"; }
    }
    static void Report(string name, Action action)
    {
        try { action(); Console.WriteLine($"{name};ok"); }
        catch (Exception e) { Console.WriteLine($"{name};THREW:{e.GetType().FullName}:{e.Message}"); }
    }
    sealed class StatusProbe(IEnumerable source) : CollectionView(source)
    {
        public override bool NeedsRefresh => base.NeedsRefresh;
    }
}
