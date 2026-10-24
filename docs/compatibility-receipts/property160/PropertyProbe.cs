using System.ComponentModel;
using System.Windows.Threading;

internal static class Program
{
    private static int Main()
    {
        var source = new Source();
        var specificCalls = 0;
        var wildcardCalls = 0;
        EventHandler<PropertyChangedEventArgs> specific = (_, _) => specificCalls++;
        EventHandler<PropertyChangedEventArgs> wildcard = (_, _) => wildcardCalls++;
        PropertyChangedEventManager.AddHandler(source, specific, "Name");
        PropertyChangedEventManager.AddHandler(source, wildcard, string.Empty);
        source.Raise("nAME");
        source.Raise(null);
        PropertyChangedEventManager.RemoveHandler(source, specific, "Name");
        PropertyChangedEventManager.RemoveHandler(source, wildcard, string.Empty);
        var detached = source.Attached == 0;

        PropertyChangedEventManager.AddHandler(source, specific, "Cached");
        source.Raise(string.Empty);
        PropertyChangedEventManager.RemoveHandler(source, specific, "Cached");
        var cacheDelayedDetach = source.Attached == 1;
        Dispatcher.CurrentDispatcher.InvokeShutdown();
        if (specificCalls != 3 || wildcardCalls != 2 || !detached || !cacheDelayedDetach || source.Attached != 0)
        {
            return 1;
        }

        Console.WriteLine("Property routing, aggregate delivery, cached removal and shutdown detachment passed.");
        return 0;
    }

    private sealed class Source : INotifyPropertyChanged
    {
        private PropertyChangedEventHandler? _changed;
        internal int Attached { get; private set; }
        public event PropertyChangedEventHandler? PropertyChanged
        {
            add { Attached++; _changed += value; }
            remove { Attached--; _changed -= value; }
        }

        internal void Raise(string? propertyName) => _changed?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
