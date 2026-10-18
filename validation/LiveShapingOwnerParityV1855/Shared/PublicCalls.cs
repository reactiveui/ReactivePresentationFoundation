#nullable disable
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Text.Json;

public static class LiveShapingReferenceCallerV1855
{
    public static string Run()
    {
        var rows = new List<object>();
        var concrete = new ExplicitView();
        ICollectionViewLiveShaping view = concrete;
        rows.Add(new { id = "identity", assembly = typeof(ICollectionViewLiveShaping).Assembly.FullName, noPrerequisites = typeof(ICollectionViewLiveShaping).GetInterfaces().Length == 0, sourceAssignable = view is IDerived });
        rows.Add(new { id = "capabilities", sorting = view.CanChangeLiveSorting, filtering = view.CanChangeLiveFiltering, grouping = view.CanChangeLiveGrouping });
        foreach (bool? state in new bool?[] { null, false, true, null })
        {
            view.IsLiveSorting = state;
            view.IsLiveFiltering = state;
            view.IsLiveGrouping = state;
            rows.Add(new { id = "state", sorting = view.IsLiveSorting, filtering = view.IsLiveFiltering, grouping = view.IsLiveGrouping });
        }
        var notifications = new List<string>();
        var collections = new[] { view.LiveSortingProperties, view.LiveFilteringProperties, view.LiveGroupingProperties };
        for (int i = 0; i < collections.Length; i++)
        {
            var collection = collections[i];
            collection.CollectionChanged += (_, e) => notifications.Add(e.Action.ToString());
            collection.Add("Name"); collection.Add(null); collection.Add("Name");
            collection[0] = "世界"; collection.Move(2, 0); collection.RemoveAt(1);
            rows.Add(new { id = "properties", index = i, values = collection.ToArray(), stable = ReferenceEquals(collection, i == 0 ? view.LiveSortingProperties : i == 1 ? view.LiveFilteringProperties : view.LiveGroupingProperties) });
            collection.Clear();
        }
        rows.Add(new { id = "notifications", values = notifications });
        ICollectionViewLiveShaping independent = new PublicView();
        independent.IsLiveSorting = true; independent.IsLiveFiltering = false; independent.IsLiveGrouping = null;
        rows.Add(new { id = "public-and-independent", sorting = independent.IsLiveSorting, filtering = independent.IsLiveFiltering, grouping = independent.IsLiveGrouping, noEnumerable = independent is not System.Collections.IEnumerable });
        rows.Add(new { id = "null-collections", sorting = independent.LiveSortingProperties is null, filtering = independent.LiveFilteringProperties is null, grouping = independent.LiveGroupingProperties is null });
        rows.Add(new { id = "dispatch", concrete.GetCalls, concrete.SetCalls, capabilities = concrete.CapabilityCalls });
        return JsonSerializer.Serialize(rows, new JsonSerializerOptions { WriteIndented = true });
    }

    public interface IDerived : ICollectionViewLiveShaping { }
    public sealed class ExplicitView : IDerived
    {
        private readonly ObservableCollection<string> sorting = new(), filtering = new(), grouping = new();
        private bool? sort, filter, group;
        public int GetCalls { get; private set; }
        public int SetCalls { get; private set; }
        public int CapabilityCalls { get; private set; }
        bool ICollectionViewLiveShaping.CanChangeLiveSorting { get { CapabilityCalls++; return true; } }
        bool ICollectionViewLiveShaping.CanChangeLiveFiltering { get { CapabilityCalls++; return false; } }
        bool ICollectionViewLiveShaping.CanChangeLiveGrouping { get { CapabilityCalls++; return true; } }
        bool? ICollectionViewLiveShaping.IsLiveSorting { get { GetCalls++; return sort; } set { SetCalls++; sort = value; } }
        bool? ICollectionViewLiveShaping.IsLiveFiltering { get { GetCalls++; return filter; } set { SetCalls++; filter = value; } }
        bool? ICollectionViewLiveShaping.IsLiveGrouping { get { GetCalls++; return group; } set { SetCalls++; group = value; } }
        ObservableCollection<string> ICollectionViewLiveShaping.LiveSortingProperties { get { GetCalls++; return sorting; } }
        ObservableCollection<string> ICollectionViewLiveShaping.LiveFilteringProperties { get { GetCalls++; return filtering; } }
        ObservableCollection<string> ICollectionViewLiveShaping.LiveGroupingProperties { get { GetCalls++; return grouping; } }
    }
    public sealed class PublicView : ICollectionViewLiveShaping
    {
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
