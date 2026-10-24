using System.Collections;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Windows.Data;

internal static class Program
{
    [DynamicDependency(DynamicallyAccessedMemberTypes.PublicConstructors, typeof(CustomView))]
    private static int Main()
    {
        var items = new ArrayList { "first", "last" };
        var source = new CollectionViewSource();
        var initialization = (ISupportInitialize)source;
        initialization.BeginInit();
        source.CollectionViewType = typeof(CustomView);
        source.Source = new ListSource(items);
        initialization.EndInit();
        if (source.View is not CustomView view || !ReferenceEquals(view.SourceCollection, items)
            || !Equals(view.CurrentItem, "first"))
        {
            return 1;
        }

        source.Source = items;
        initialization.EndInit();
        if (!ReferenceEquals(source.View, view) || CustomView.Constructions != 1)
        {
            return 2;
        }

        Console.WriteLine("Native AOT custom view construction, backing-list argument, cached aliases and lazy currency passed.");
        return 0;
    }

    private sealed class ListSource(IList items) : IListSource
    {
        public bool ContainsListCollection => false;

        public IList GetList() => items;
    }
}

public sealed class CustomView : CollectionView
{
    public CustomView(IEnumerable source) : base(source) => Constructions++;

    public static int Constructions { get; private set; }
}
