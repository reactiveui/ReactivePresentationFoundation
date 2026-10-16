#nullable disable
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Text.Json;

public static class Calls
{
    public static string Run()
    {
        var rows = new List<object>();
        var implementation = new ExplicitView();
        IItemProperties items = implementation;
        ICollectionViewLiveShaping view = implementation;
        rows.Add(new { id="capabilities", sorting=view.CanChangeLiveSorting, filtering=view.CanChangeLiveFiltering, grouping=view.CanChangeLiveGrouping });
        foreach (bool? state in new bool?[] { null, false, true, null })
        {
            view.IsLiveSorting=state;
            view.IsLiveFiltering=state;
            view.IsLiveGrouping=state;
            rows.Add(new { id="state", sorting=view.IsLiveSorting, filtering=view.IsLiveFiltering, grouping=view.IsLiveGrouping });
        }
        var notifications = new List<string>();
        var collections = new[] { view.LiveSortingProperties, view.LiveFilteringProperties, view.LiveGroupingProperties };
        for (int index=0; index<collections.Length; index++)
        {
            var collection=collections[index];
            collection.CollectionChanged += (_, e) => notifications.Add(e.Action.ToString());
            collection.Add("Name"); collection.Add(null); collection.Add("Name");
            collection[0]="世界"; collection.Move(2,0); collection.RemoveAt(1);
            rows.Add(new { id="properties", index, values=collection.ToArray(), stable=ReferenceEquals(collection, index==0?view.LiveSortingProperties:index==1?view.LiveFilteringProperties:view.LiveGroupingProperties) });
            collection.Clear();
        }
        rows.Add(new { id="notifications", values=notifications });
        ReadOnlyCollection<ItemPropertyInfo> properties=items.ItemProperties;
        rows.Add(new { id="items", stable=ReferenceEquals(properties,items.ItemProperties), count=properties.Count, name=properties[0].Name, type=properties[0].PropertyType.FullName, descriptor=properties[0].Descriptor.ToString() });
        try { ((IList<ItemPropertyInfo>)properties).Add(new ItemPropertyInfo("Other",typeof(int),null)); throw new InvalidOperationException("Mutation unexpectedly allowed"); }
        catch(NotSupportedException error) { rows.Add(new { id="read-only", error=error.GetType().FullName }); }
        var nullableImplementation = new NullView();
        rows.Add(new { id="null-collections", items=((IItemProperties)nullableImplementation).ItemProperties is null, sorting=((ICollectionViewLiveShaping)nullableImplementation).LiveSortingProperties is null, filtering=((ICollectionViewLiveShaping)nullableImplementation).LiveFilteringProperties is null, grouping=((ICollectionViewLiveShaping)nullableImplementation).LiveGroupingProperties is null });
        rows.Add(new { id="dispatch", getCalls=implementation.GetCalls, setCalls=implementation.SetCalls });
        return JsonSerializer.Serialize(rows,new JsonSerializerOptions { WriteIndented=true });
    }
    public sealed class ExplicitView : IItemProperties, ICollectionViewLiveShaping
    {
        private readonly ReadOnlyCollection<ItemPropertyInfo> items=new(new[] { new ItemPropertyInfo("Name",typeof(string),"descriptor") });
        private readonly ObservableCollection<string> sorting=new(), filtering=new(), grouping=new();
        private bool? sort, filter, group;
        public int GetCalls { get; private set; }
        public int SetCalls { get; private set; }
        ReadOnlyCollection<ItemPropertyInfo> IItemProperties.ItemProperties { get { GetCalls++; return items; } }
        bool ICollectionViewLiveShaping.CanChangeLiveSorting => true;
        bool ICollectionViewLiveShaping.CanChangeLiveFiltering => false;
        bool ICollectionViewLiveShaping.CanChangeLiveGrouping => true;
        bool? ICollectionViewLiveShaping.IsLiveSorting { get { GetCalls++; return sort; } set { SetCalls++; sort=value; } }
        bool? ICollectionViewLiveShaping.IsLiveFiltering { get { GetCalls++; return filter; } set { SetCalls++; filter=value; } }
        bool? ICollectionViewLiveShaping.IsLiveGrouping { get { GetCalls++; return group; } set { SetCalls++; group=value; } }
        ObservableCollection<string> ICollectionViewLiveShaping.LiveSortingProperties => sorting;
        ObservableCollection<string> ICollectionViewLiveShaping.LiveFilteringProperties => filtering;
        ObservableCollection<string> ICollectionViewLiveShaping.LiveGroupingProperties => grouping;
    }
    public sealed class NullView : IItemProperties, ICollectionViewLiveShaping
    {
        public ReadOnlyCollection<ItemPropertyInfo> ItemProperties => null;
        public bool CanChangeLiveSorting => false;
        public bool CanChangeLiveFiltering => false;
        public bool CanChangeLiveGrouping => false;
        public bool? IsLiveSorting { get; set; }
        public bool? IsLiveFiltering { get; set; }
        public bool? IsLiveGrouping { get; set; }
        public ObservableCollection<string> LiveSortingProperties => null;
        public ObservableCollection<string> LiveFilteringProperties => null;
        public ObservableCollection<string> LiveGroupingProperties => null;
    }
}
