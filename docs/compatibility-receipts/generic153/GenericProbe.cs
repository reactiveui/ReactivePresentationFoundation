using System.Diagnostics.CodeAnalysis;
using System.Windows;
using System.Windows.Threading;

internal static class Program
{
    private static int _calls;

    [DynamicDependency(DynamicallyAccessedMemberTypes.PublicEvents, typeof(Source))]
    private static int Main()
    {
        var source = new Source();
        WeakEventManager<Source, EventArgs>.AddHandler(source, nameof(Source.Changed), OnChanged);
        source.Raise();
        var worker = new Thread(source.Raise);
        worker.Start();
        worker.Join();
        WeakEventManager<Source, EventArgs>.RemoveHandler(source, nameof(Source.Changed), OnChanged);
        source.Raise();
        Dispatcher.CurrentDispatcher.InvokeShutdown();
        if (_calls != 2 || source.Attached != 0)
        {
            return 1;
        }

        Console.WriteLine("Rooted generic event reflection, worker delivery and final detachment passed.");
        return 0;
    }

    private static void OnChanged(object? sender, EventArgs args) => Interlocked.Increment(ref _calls);

    private sealed class Source
    {
        private EventHandler<EventArgs>? _changed;
        internal int Attached { get; private set; }
        public event EventHandler<EventArgs> Changed
        {
            add { Attached++; _changed += value; }
            remove { Attached--; _changed -= value; }
        }

        internal void Raise() => _changed?.Invoke(this, EventArgs.Empty);
    }
}
