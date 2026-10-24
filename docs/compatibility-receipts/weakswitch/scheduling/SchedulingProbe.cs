using System.ComponentModel;
using System.Windows.Threading;

internal static class Program
{
    private static int Main(string[] args)
    {
        var improved = args.Length > 0 && args[0] == "true";
        AppContext.SetSwitch("Switch.MS.Internal.EnableCleanupSchedulingImprovements", improved);
        AppContext.SetSwitch("Switch.MS.Internal.EnableWeakEventMemoryImprovements", args.Length > 1 && args[1] == "true");
        var dispatcher = Dispatcher.CurrentDispatcher;
        var source = new Source();
        var calls = 0;
        EventHandler<PropertyChangedEventArgs> handler = (_, _) => calls++;
        PropertyChangedEventManager.AddHandler(source, handler, "Name");
        source.Raise(null);
        PropertyChangedEventManager.RemoveHandler(source, handler, "Name");
        var delayed = source.Attached == 1;
        GC.Collect();
        GC.WaitForPendingFinalizers();
        var frame = new DispatcherFrame();
        var deadline = new DispatcherTimer(TimeSpan.FromSeconds(3), DispatcherPriority.Normal,
            (_, _) => frame.Continue = false, dispatcher);
        var poll = new DispatcherTimer(TimeSpan.FromMilliseconds(10), DispatcherPriority.ContextIdle,
            (_, _) => { if (source.Attached == 0) frame.Continue = false; }, dispatcher);
        Dispatcher.PushFrame(frame);
        poll.Stop();
        deadline.Stop();
        var detached = source.Attached == 0;
        dispatcher.InvokeShutdown();
        GC.KeepAlive(handler);
        GC.KeepAlive(source);
        if (!delayed || !detached || calls != 1)
        {
            return 1;
        }

        Console.WriteLine("Scheduled property cleanup passed; scheduling=" + improved + "; memory=" + (args.Length > 1 ? args[1] : "false"));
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

        internal void Raise(string? name) => _changed?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
