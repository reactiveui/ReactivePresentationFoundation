using System;
using System.Collections;
using System.Windows.Data;
class Program
{
    [STAThread]
    static void Main()
    {
        var source = new CollectionViewSource { Source = new ArrayList { "first", "second" } };
        Console.WriteLine($"initial {source.View.GetType().FullName} {source.CanChangeLiveSorting}/{source.IsLiveSorting} {source.CanChangeLiveFiltering}/{source.IsLiveFiltering} {source.CanChangeLiveGrouping}/{source.IsLiveGrouping}");
        source.IsLiveSortingRequested = true;
        source.IsLiveFilteringRequested = true;
        source.IsLiveGroupingRequested = true;
        Console.WriteLine($"requested {source.CanChangeLiveSorting}/{source.IsLiveSorting} {source.CanChangeLiveFiltering}/{source.IsLiveFiltering} {source.CanChangeLiveGrouping}/{source.IsLiveGrouping}");
        source.Source = new ArrayList { "replacement" };
        Console.WriteLine($"replacement {source.CanChangeLiveSorting}/{source.IsLiveSorting} {source.CanChangeLiveFiltering}/{source.IsLiveFiltering} {source.CanChangeLiveGrouping}/{source.IsLiveGrouping}");
    }
}