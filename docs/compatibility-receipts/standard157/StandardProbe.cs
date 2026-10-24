using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Threading;

internal static class Program
{
    private static int Main()
    {
        var collection = new ObservableCollection<string>();
        var collectionCalls = 0;
        EventHandler<NotifyCollectionChangedEventArgs> collectionHandler = (_, _) => collectionCalls++;
        CollectionChangedEventManager.AddHandler(collection, collectionHandler);
        collection.Add("one");
        CollectionChangedEventManager.RemoveHandler(collection, collectionHandler);
        collection.Add("two");

        var view = new ListCollectionView(new ArrayList { "one", "two" });
        _ = view.MoveCurrentToFirst();
        var changingCalls = 0;
        var changedCalls = 0;
        var cancel = true;
        EventHandler<CurrentChangingEventArgs> changing = (_, args) =>
        {
            changingCalls++;
            args.Cancel = cancel;
        };
        EventHandler<EventArgs> changed = (_, _) => changedCalls++;
        CurrentChangingEventManager.AddHandler(view, changing);
        CurrentChangedEventManager.AddHandler(view, changed);
        _ = view.MoveCurrentToNext();
        var retainedFirst = Equals(view.CurrentItem, "one");
        cancel = false;
        _ = view.MoveCurrentToNext();
        var reachedSecond = Equals(view.CurrentItem, "two");
        CurrentChangingEventManager.RemoveHandler(view, changing);
        CurrentChangedEventManager.RemoveHandler(view, changed);
        _ = view.MoveCurrentToFirst();
        Dispatcher.CurrentDispatcher.InvokeShutdown();
        if (collectionCalls != 1 || changingCalls != 2 || changedCalls != 1 || !retainedFirst || !reachedSecond)
        {
            return 1;
        }

        Console.WriteLine("Collection delivery, current-item cancellation and manager detachment passed.");
        return 0;
    }
}
